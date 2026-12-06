using Diplomna.Core.Common;
using Diplomna.Data;
using Diplomna.Data.Models;
using Diplomna.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    public class InvitationService : IInvitationService
    {
        private readonly ApplicationDbContext dbContext;

        public InvitationService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult<int>> AcceptAsync(int invitationId, string userId)
        {
            var invitation = await this.FindPendingAsync(invitationId, userId);

            if (invitation == null)
            {
                return ServiceResult<int>.NotFound("This invitation is no longer available.");
            }

            var alreadyMember = await this.dbContext.LabMembers
                .AnyAsync(lm => lm.LabId == invitation.LabId && lm.UserId == userId);

            if (!alreadyMember)
            {
                this.dbContext.LabMembers.Add(new LabMember
                {
                    LabId = invitation.LabId,
                    UserId = userId,
                    Role = LabRole.Member
                });
            }

            await this.AnswerAsync(invitation, InvitationStatus.Accepted);

            return ServiceResult<int>.Success(invitation.LabId);
        }

        public async Task<ServiceResult> DeclineAsync(int invitationId, string userId)
        {
            var invitation = await this.FindPendingAsync(invitationId, userId);

            if (invitation == null)
            {
                return ServiceResult.NotFound("This invitation is no longer available.");
            }

            await this.AnswerAsync(invitation, InvitationStatus.Declined);

            return ServiceResult.Success();
        }

        private Task<LabInvitation?> FindPendingAsync(int invitationId, string userId)
            => this.dbContext.LabInvitations
                .FirstOrDefaultAsync(i => i.Id == invitationId
                    && i.InvitedUserId == userId
                    && i.Status == InvitationStatus.Pending
                    && !i.Lab.IsDeleted);

        private async Task AnswerAsync(LabInvitation invitation, InvitationStatus status)
        {
            invitation.Status = status;
            invitation.RespondedOn = DateTime.UtcNow;

            var notifications = await this.dbContext.Notifications
                .Where(n => n.LabInvitationId == invitation.Id)
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }

            await this.dbContext.SaveChangesAsync();
        }
    }
}
