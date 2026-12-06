using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Items;
using Diplomna.Core.DTOs.ShoppingList;
using Diplomna.Data;
using Diplomna.Data.Models;
using Diplomna.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.Services
{
    public class ShoppingListService : IShoppingListService
    {
        private readonly ApplicationDbContext dbContext;

        public ShoppingListService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult<List<ShoppingListEntryDto>>> GetAsync(int labId, string userId)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<List<ShoppingListEntryDto>>.NotFound(LabQueries.LabNotFound);
            }

            var entries = await this.OpenEntries(labId)
                .AsNoTracking()
                .OrderByDescending(e => e.AddedOn)
                .Select(e => new ShoppingListEntryDto
                {
                    Id = e.Id,
                    Name = e.Name,
                    Description = e.Description,
                    ImageUrl = e.ImageUrl,
                    Quantity = e.Quantity,
                    UnitPrice = e.UnitPrice,
                    TotalPrice = e.UnitPrice * e.Quantity,
                    SectorId = e.SectorId,
                    SectorName = e.Sector.Name,
                    AddedByUserName = e.AddedBy.UserName!,
                    AddedOn = e.AddedOn
                })
                .ToListAsync();

            return ServiceResult<List<ShoppingListEntryDto>>.Success(entries);
        }

        public async Task<ServiceResult<ShoppingListEntryDto>> AddAsync(int labId, string userId, NewItemDto dto)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<ShoppingListEntryDto>.NotFound(LabQueries.LabNotFound);
            }

            var sector = await this.dbContext.Sectors
                .FirstOrDefaultAsync(s => s.Id == dto.SectorId && s.LabId == labId && !s.IsDeleted);

            if (sector == null)
            {
                return ServiceResult<ShoppingListEntryDto>.Invalid("Choose a sector.", nameof(NewItemDto.SectorId));
            }

            var entry = new ShoppingListItem
            {
                LabId = labId,
                SectorId = sector.Id,
                Name = dto.Name.Trim(),
                Description = ItemInventory.CleanOptional(dto.Description),
                ImageUrl = dto.ImageUrl,
                Quantity = dto.Quantity,
                UnitPrice = dto.Price,
                AddedById = userId
            };

            this.dbContext.ShoppingListItems.Add(entry);
            await this.dbContext.SaveChangesAsync();

            var userName = await this.dbContext.Users
                .Where(u => u.Id == userId)
                .Select(u => u.UserName!)
                .FirstAsync();

            return ServiceResult<ShoppingListEntryDto>.Success(new ShoppingListEntryDto
            {
                Id = entry.Id,
                Name = entry.Name,
                Description = entry.Description,
                ImageUrl = entry.ImageUrl,
                Quantity = entry.Quantity,
                UnitPrice = entry.UnitPrice,
                TotalPrice = entry.TotalPrice,
                SectorId = sector.Id,
                SectorName = sector.Name,
                AddedByUserName = userName,
                AddedOn = entry.AddedOn
            });
        }

        public async Task<ServiceResult> RemoveAsync(int labId, int entryId, string userId)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult.NotFound(LabQueries.LabNotFound);
            }

            var entry = await this.OpenEntries(labId).FirstOrDefaultAsync(e => e.Id == entryId);

            if (entry == null)
            {
                return ServiceResult.NotFound("This item is no longer on the to-buy list.");
            }

            entry.IsRemoved = true;
            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult<PurchaseResultDto>> BuyAsync(int labId, string userId, IReadOnlyCollection<int> entryIds)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<PurchaseResultDto>.NotFound(LabQueries.LabNotFound);
            }

            var ids = entryIds.Distinct().ToList();

            var entries = await this.OpenEntries(labId)
                .Where(e => ids.Contains(e.Id))
                .OrderBy(e => e.AddedOn)
                .ToListAsync();

            if (entries.Count == 0 || entries.Count != ids.Count)
            {
                return ServiceResult<PurchaseResultDto>.Invalid(
                    "Some of the selected items are no longer on the to-buy list. Refresh and try again.");
            }

            var purchase = new Purchase
            {
                LabId = labId,
                BoughtById = userId
            };

            var inventory = new ItemInventory(this.dbContext);

            foreach (var entry in entries)
            {
                var (item, created) = await inventory.FindOrCreateAsync(
                    labId, entry.SectorId, entry.Name, entry.Description, entry.ImageUrl, entry.UnitPrice);

                var line = new PurchaseLine
                {
                    ItemName = item.Name,
                    Quantity = entry.Quantity,
                    UnitPrice = entry.UnitPrice,
                    CreatedItem = created,
                    ShoppingListItem = entry,
                    Item = item
                };

                for (var i = 0; i < entry.Quantity; i++)
                {
                    var unit = new ItemUnit { Condition = ItemCondition.New, PurchaseLine = line };
                    item.Units.Add(unit);
                    line.Units.Add(unit);
                }

                purchase.Lines.Add(line);
                entry.IsPurchased = true;

                this.dbContext.ItemLogs.Add(new ItemLog
                {
                    Action = ItemLogAction.Bought,
                    QuantityChange = entry.Quantity,
                    ItemName = item.Name,
                    LabId = labId,
                    Item = item,
                    UserId = userId
                });
            }

            this.dbContext.Purchases.Add(purchase);
            await this.AddPurchaseNotificationsAsync(labId, userId, purchase, entries);

            await this.dbContext.SaveChangesAsync();

            return ServiceResult<PurchaseResultDto>.Success(new PurchaseResultDto
            {
                PurchaseId = purchase.Id,
                EntryCount = entries.Count,
                UnitCount = entries.Sum(e => e.Quantity),
                TotalPrice = entries.Sum(e => e.TotalPrice)
            });
        }

        /// <summary>
        /// "You bought ..." for the buyer, "{user} bought ..." for every owner and admin.
        /// </summary>
        private async Task AddPurchaseNotificationsAsync(
            int labId, string buyerId, Purchase purchase, List<ShoppingListItem> entries)
        {
            var labName = await this.dbContext.Labs.Where(l => l.Id == labId).Select(l => l.Name).FirstAsync();
            var buyerName = await this.dbContext.Users.Where(u => u.Id == buyerId).Select(u => u.UserName!).FirstAsync();

            var itemWord = entries.Count == 1 ? "item" : "items";
            var summary = NotificationText.Summary(entries.Select(e => (e.Name, e.Quantity)));
            var details = $"bought {entries.Count} {itemWord} in {labName}: {summary}.";

            var recipients = (await this.dbContext.GetLabManagerIdsAsync(labId))
                .Append(buyerId)
                .Distinct();

            foreach (var recipientId in recipients)
            {
                var message = recipientId == buyerId ? $"You {details}" : $"{buyerName} {details}";

                this.dbContext.Notifications.Add(new Notification
                {
                    UserId = recipientId,
                    Type = NotificationType.Purchase,
                    Message = NotificationText.Fit(message),
                    Purchase = purchase
                });
            }
        }

        /// <summary>
        /// Entries still waiting to be bought, in sectors that still exist.
        /// </summary>
        private IQueryable<ShoppingListItem> OpenEntries(int labId)
            => this.dbContext.ShoppingListItems
                .Where(e => e.LabId == labId && !e.IsPurchased && !e.IsRemoved && !e.Sector.IsDeleted);
    }
}
