using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Notifications;
using Diplomna.Data;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    public class NotificationService : INotificationService
    {
        private const int MaxNotifications = 50;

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

            return notifications
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    Type = n.Type,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedOn = n.CreatedOn,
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
                    Purchase = n.Purchase
                })
                .ToList();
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
