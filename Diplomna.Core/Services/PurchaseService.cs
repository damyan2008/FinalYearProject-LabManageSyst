using Diplomna.Core.Common;
using Diplomna.Data;
using Diplomna.Data.Models;
using Diplomna.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    public class PurchaseService : IPurchaseService
    {
        private const string PurchaseNotFound = "Purchase not found.";

        private readonly ApplicationDbContext dbContext;

        public PurchaseService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<string?> GetRevertBlockReasonAsync(int purchaseId, string userId)
        {
            var purchase = await this.dbContext.Purchases
                .AsNoTracking()
                .Include(p => p.Lines)
                .FirstOrDefaultAsync(p => p.Id == purchaseId);

            if (purchase == null)
            {
                return PurchaseNotFound;
            }

            var (_, reason) = await this.CheckAsync(purchase, userId);
            return reason;
        }

        public async Task<ServiceResult> RevertAsync(int purchaseId, string userId)
        {
            var purchase = await this.dbContext.Purchases
                .Include(p => p.Lines)
                .FirstOrDefaultAsync(p => p.Id == purchaseId);

            // Only people who were told about the purchase (buyer + lab admins at the time)
            // or current members know it exists; everyone else gets a plain 404.
            var isKnownToUser = purchase != null
                && (purchase.BoughtById == userId
                    || await this.dbContext.Notifications.AnyAsync(n => n.PurchaseId == purchaseId && n.UserId == userId)
                    || await this.dbContext.GetLabRoleAsync(purchase.LabId, userId) != null);

            if (purchase == null || !isKnownToUser)
            {
                return ServiceResult.NotFound(PurchaseNotFound);
            }

            var (isPermissionProblem, reason) = await this.CheckAsync(purchase, userId);

            if (reason != null)
            {
                return isPermissionProblem ? ServiceResult.Forbidden(reason) : ServiceResult.Invalid(reason);
            }

            var lineIds = purchase.Lines.Select(l => l.Id).ToList();

            // 1. Remove the units this purchase added (and any autobuy "unticked piece" marks on them).
            var units = await this.dbContext.ItemUnits
                .Where(u => u.PurchaseLineId != null && lineIds.Contains(u.PurchaseLineId.Value))
                .ToListAsync();
            var unitIds = units.Select(u => u.Id).ToList();
            var exclusions = await this.dbContext.AutoBuyExcludedUnits
                .IgnoreQueryFilters()
                .Where(e => unitIds.Contains(e.ItemUnitId))
                .ToListAsync();
            this.dbContext.AutoBuyExcludedUnits.RemoveRange(exclusions);
            this.dbContext.ItemUnits.RemoveRange(units);

            // Autobuy: the worn pieces it replaced come back.
            var replacedUnits = await this.dbContext.ItemUnits
                .IgnoreQueryFilters()
                .Where(u => u.ReplacedByPurchaseLineId != null && lineIds.Contains(u.ReplacedByPurchaseLineId.Value))
                .ToListAsync();
            foreach (var unit in replacedUnits)
            {
                unit.IsDeleted = false;
                unit.DeletedOn = null;
                unit.ReplacedByPurchaseLineId = null;
            }

            // 2. Items that only existed because of this purchase are hidden (soft delete).
            var createdItemIds = purchase.Lines
                .Where(l => l.CreatedItem && l.ItemId != null)
                .Select(l => l.ItemId!.Value)
                .ToList();
            var createdItems = await this.dbContext.Items
                .Where(i => createdItemIds.Contains(i.Id))
                .ToListAsync();
            foreach (var item in createdItems)
            {
                item.IsDeleted = true;
            }

            // 3. The entries go back on the to-buy list (autobuy lines have none).
            var entryIds = purchase.Lines
                .Where(l => l.ShoppingListItemId != null)
                .Select(l => l.ShoppingListItemId!.Value)
                .ToList();
            var entries = await this.dbContext.ShoppingListItems
                .Where(e => entryIds.Contains(e.Id))
                .ToListAsync();
            foreach (var entry in entries)
            {
                entry.IsPurchased = false;
            }

            foreach (var line in purchase.Lines)
            {
                this.dbContext.ItemLogs.Add(new ItemLog
                {
                    Action = ItemLogAction.PurchaseReverted,
                    QuantityChange = -line.Quantity,
                    ItemName = line.ItemName,
                    LabId = purchase.LabId,
                    ItemId = line.ItemId,
                    UserId = userId
                });
            }

            purchase.IsReverted = true;
            purchase.RevertedOn = DateTime.UtcNow;
            purchase.RevertedById = userId;

            await this.AddRevertNotificationsAsync(purchase, userId);

            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        /// <summary>
        /// Tells the buyer and every owner of the lab that the purchase was reverted.
        /// </summary>
        private async Task AddRevertNotificationsAsync(Purchase purchase, string reverterId)
        {
            var labName = await this.dbContext.Labs
                .Where(l => l.Id == purchase.LabId)
                .Select(l => l.Name)
                .FirstAsync();

            var userNames = await this.dbContext.Users
                .Where(u => u.Id == reverterId || u.Id == purchase.BoughtById)
                .ToDictionaryAsync(u => u.Id, u => u.UserName!);

            var reverterName = userNames[reverterId];
            var buyerName = userNames[purchase.BoughtById];
            var summary = NotificationText.Summary(purchase.Lines.Select(l => (l.ItemName, l.Quantity)));

            var ownerIds = await this.dbContext.LabMembers
                .Where(lm => lm.LabId == purchase.LabId && lm.Role == LabRole.Owner)
                .Select(lm => lm.UserId)
                .ToListAsync();

            var recipients = ownerIds.Append(purchase.BoughtById).Distinct();

            foreach (var recipientId in recipients)
            {
                // Whose purchase, from the recipient's point of view.
                var whose = recipientId == purchase.BoughtById ? "your"
                    : reverterId == purchase.BoughtById ? "their"
                    : $"{buyerName}'s";
                var who = recipientId == reverterId ? "You" : reverterName;
                var what = purchase.AutoBuySettingId != null ? "autobuy purchase" : "purchase";

                this.dbContext.Notifications.Add(new Notification
                {
                    UserId = recipientId,
                    Type = NotificationType.PurchaseReverted,
                    LabId = purchase.LabId,
                    Message = NotificationText.Fit($"{who} reverted {whose} {what} in {labName}: {summary}."),
                    PurchaseId = purchase.Id
                });
            }
        }

        /// <summary>
        /// A purchase can be reverted by its buyer or a current owner/admin of the lab,
        /// once, and only while none of the bought units has been touched.
        /// </summary>
        private async Task<(bool IsPermissionProblem, string? Reason)> CheckAsync(Purchase purchase, string userId)
        {
            if (purchase.IsReverted)
            {
                return (false, "This purchase was already reverted.");
            }

            var role = await this.dbContext.GetLabRoleAsync(purchase.LabId, userId);

            if (role == null)
            {
                return (true, "You are no longer a member of this lab.");
            }

            if (purchase.BoughtById != userId && role < LabRole.Administrator)
            {
                return (true, "Only the buyer or the lab's owners and admins can revert a purchase.");
            }

            var lineIds = purchase.Lines.Select(l => l.Id).ToList();

            // IgnoreQueryFilters: also see units of items that were hidden in the meantime.
            var units = await this.dbContext.ItemUnits
                .IgnoreQueryFilters()
                .Where(u => u.PurchaseLineId != null && lineIds.Contains(u.PurchaseLineId.Value))
                .Select(u => new
                {
                    u.ConditionChangedOn,
                    UnitIsDeleted = u.IsDeleted,
                    ItemIsDeleted = u.Item.IsDeleted,
                    SectorIsDeleted = u.Item.Sector.IsDeleted
                })
                .ToListAsync();

            if (units.Count != purchase.Lines.Sum(l => l.Quantity)
                || units.Any(u => u.UnitIsDeleted || u.ItemIsDeleted || u.SectorIsDeleted))
            {
                return (false, "Some of the bought items were removed since.");
            }

            if (units.Any(u => u.ConditionChangedOn != null))
            {
                return (false, "Some of the bought items were edited since (condition changed).");
            }

            var createdItemIds = purchase.Lines
                .Where(l => l.CreatedItem && l.ItemId != null)
                .Select(l => l.ItemId!.Value)
                .ToList();

            if (createdItemIds.Count > 0)
            {
                var createdItemEdited = await this.dbContext.Items
                    .IgnoreQueryFilters()
                    .AnyAsync(i => createdItemIds.Contains(i.Id) && i.ModifiedOn != null);

                if (createdItemEdited)
                {
                    return (false, "Some of the bought items were edited since.");
                }

                // Units added later to an item this purchase created would disappear with it.
                var hasOtherUnits = await this.dbContext.ItemUnits
                    .IgnoreQueryFilters()
                    .AnyAsync(u => createdItemIds.Contains(u.ItemId)
                        && !u.IsDeleted
                        && (u.PurchaseLineId == null || !lineIds.Contains(u.PurchaseLineId.Value)));

                if (hasOtherUnits)
                {
                    return (false, "More units were added to a newly bought item since.");
                }
            }

            return (false, null);
        }
    }
}
