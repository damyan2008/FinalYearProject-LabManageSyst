using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Notifications;
using Diplomna.Data;
using Diplomna.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    public class NotificationService : INotificationService
    {
        private const int MaxNotifications = 100;

        private readonly ApplicationDbContext dbContext;
        private readonly IPurchaseService purchaseService;

        public NotificationService(ApplicationDbContext dbContext, IPurchaseService purchaseService)
        {
            this.dbContext = dbContext;
            this.purchaseService = purchaseService;
        }

        public async Task<List<NotificationDto>> GetForUserAsync(string userId)
        {
            var notifications = await this.dbContext.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedOn)
                .Take(MaxNotifications)
                .Select(n => new
                {
                    n.Id,
                    n.Type,
                    n.Message,
                    n.IsRead,
                    n.CreatedOn,
                    n.AutoBuyRequestId,
                    n.LabId,
                    LabName = n.Lab == null ? null : n.Lab.Name,
                    Invitation = n.LabInvitation == null ? null : new
                    {
                        n.LabInvitation.Id,
                        n.LabInvitation.Status,
                        n.LabInvitation.LabId,
                        LabName = n.LabInvitation.Lab.Name,
                        LabDescription = n.LabInvitation.Lab.Description,
                        LabIsRestricted = n.LabInvitation.Lab.IsRestricted,
                        LabMemberCount = n.LabInvitation.Lab.Members.Count,
                        InviterUserName = n.LabInvitation.InvitedBy.UserName,
                        InviterFirstName = n.LabInvitation.InvitedBy.FirstName,
                        InviterLastName = n.LabInvitation.InvitedBy.LastName,
                        n.LabInvitation.CreatedOn
                    },
                    Purchase = n.Purchase == null ? null : new PurchaseInfoDto
                    {
                        Id = n.Purchase.Id,
                        LabId = n.Purchase.LabId,
                        LabName = n.Purchase.Lab.Name,
                        BoughtByUserName = n.Purchase.BoughtBy.UserName!,
                        IsReverted = n.Purchase.IsReverted,
                        IsAutoBuy = n.Purchase.AutoBuySettingId != null,
                        RevertedByUserName = n.Purchase.RevertedBy == null ? null : n.Purchase.RevertedBy.UserName
                    }
                })
                .ToListAsync();

            // Whether the Revert button is enabled depends on the current state of the bought items.
            var purchases = notifications
                .Where(n => n.Purchase is { IsReverted: false })
                .Select(n => n.Purchase!)
                .DistinctBy(p => p.Id);

            foreach (var purchase in purchases)
            {
                purchase.RevertBlockedReason = await this.purchaseService.GetRevertBlockReasonAsync(purchase.Id, userId);
                purchase.CanRevert = purchase.RevertBlockedReason == null;
            }

            var autoBuyRequests = await this.GetAutoBuyRequestsAsync(
                notifications.Where(n => n.AutoBuyRequestId != null).Select(n => n.AutoBuyRequestId!.Value).Distinct().ToList(),
                userId);

            return notifications
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    Type = n.Type,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedOn = n.CreatedOn,
                    LabId = n.LabId,
                    LabName = n.LabName,
                    Invitation = n.Invitation == null ? null : new InvitationDto
                    {
                        Id = n.Invitation.Id,
                        Status = n.Invitation.Status,
                        LabId = n.Invitation.LabId,
                        LabName = n.Invitation.LabName,
                        LabDescription = n.Invitation.LabDescription,
                        LabIsRestricted = n.Invitation.LabIsRestricted,
                        LabMemberCount = n.Invitation.LabMemberCount,
                        InvitedByUserName = n.Invitation.InviterUserName!,
                        InvitedByDisplayName = NameFormatter.DisplayName(
                            n.Invitation.InviterFirstName, n.Invitation.InviterLastName, n.Invitation.InviterUserName!),
                        CreatedOn = n.Invitation.CreatedOn
                    },
                    Purchase = n.Purchase,
                    AutoBuyRequest = n.AutoBuyRequestId == null ? null : autoBuyRequests.GetValueOrDefault(n.AutoBuyRequestId.Value)
                })
                .Select(Classify)
                .ToList();
        }

        /// <summary>
        /// Fills in the category chip and whether there is still something to do.
        /// </summary>
        private static NotificationDto Classify(NotificationDto n)
        {
            n.Category = n.Type switch
            {
                NotificationType.LabInvitation => NotificationCategory.Invitations,
                NotificationType.AutoBuyRequest or NotificationType.AutoBuyUpdate => NotificationCategory.AutoBuy,
                NotificationType.Purchase or NotificationType.PurchaseReverted
                    => n.Purchase?.IsAutoBuy == true ? NotificationCategory.AutoBuy : NotificationCategory.Purchases,
                _ => NotificationCategory.Other
            };

            n.NeedsAction = n.Invitation?.Status == InvitationStatus.Pending
                || n.AutoBuyRequest?.CanReview == true
                || (n.Type == NotificationType.Purchase && n.Purchase is { IsReverted: false, CanRevert: true });

            return n;
        }

        /// <summary>
        /// The autobuy requests behind the notifications, with whether this user can still answer each one.
        /// </summary>
        private async Task<Dictionary<int, AutoBuyRequestInfoDto>> GetAutoBuyRequestsAsync(List<int> requestIds, string userId)
        {
            if (requestIds.Count == 0)
            {
                return new Dictionary<int, AutoBuyRequestInfoDto>();
            }

            var requests = await this.dbContext.AutoBuyRequests
                .AsNoTracking()
                .Where(r => requestIds.Contains(r.Id))
                .Select(r => new
                {
                    r.Id,
                    r.Type,
                    r.Status,
                    r.AutoBuySetting.LabId,
                    LabName = r.AutoBuySetting.Lab.Name,
                    SectorName = r.AutoBuySetting.Sector.Name,
                    r.AutoBuySetting.Name,
                    r.AutoBuySetting.Frequency,
                    r.AutoBuySetting.DayOfWeek,
                    r.AutoBuySetting.DayOfMonth,
                    r.AutoBuySetting.TimeOfDay,
                    ItemNames = r.AutoBuySetting.Items.OrderBy(si => si.Item.Name).Select(si => si.Item.Name).ToList(),
                    RequestedByUserName = r.RequestedBy.UserName!,
                    ReviewedByUserName = r.ReviewedBy == null ? null : r.ReviewedBy.UserName
                })
                .ToListAsync();

            var labIds = requests.Select(r => r.LabId).Distinct().ToList();
            var managedLabIds = await this.dbContext.LabMembers
                .Where(lm => lm.UserId == userId && labIds.Contains(lm.LabId) && !lm.Lab.IsDeleted)
                .Where(lm => lm.Role >= LabRole.Administrator)
                .Select(lm => lm.LabId)
                .ToListAsync();

            return requests.ToDictionary(
                r => r.Id,
                r => new AutoBuyRequestInfoDto
                {
                    Id = r.Id,
                    Type = r.Type,
                    Status = r.Status,
                    LabId = r.LabId,
                    LabName = r.LabName,
                    SectorName = r.SectorName,
                    SettingName = AutoBuyService.DisplayName(r.Name, r.ItemNames),
                    ScheduleText = AutoBuySchedule.Describe(r.Frequency, r.DayOfWeek, r.DayOfMonth, r.TimeOfDay),
                    ItemNames = r.ItemNames,
                    RequestedByUserName = r.RequestedByUserName,
                    ReviewedByUserName = r.ReviewedByUserName,
                    CanReview = r.Status == AutoBuyRequestStatus.Pending && managedLabIds.Contains(r.LabId)
                });
        }

        public Task<int> GetUnreadCountAsync(string userId)
            => this.dbContext.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

        public async Task<ServiceResult> MarkAsReadAsync(int notificationId, string userId)
        {
            var notification = await this.dbContext.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);

            if (notification == null)
            {
                return ServiceResult.NotFound("Notification not found.");
            }

            notification.IsRead = true;
            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public Task MarkAllAsReadAsync(string userId)
            => this.dbContext.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));
    }
}
