using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Labs;
using Diplomna.Data;
using Diplomna.Data.Models;
using Diplomna.Data.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    public class LabService : ILabService
    {
        private const string LabNotFound = LabQueries.LabNotFound;

        private readonly ApplicationDbContext dbContext;
        private readonly UserManager<ApplicationUser> userManager;

        public LabService(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
        {
            this.dbContext = dbContext;
            this.userManager = userManager;
        }

        public Task<List<LabListItemDto>> GetMyLabsAsync(string userId)
            => this.dbContext.LabMembers
                .AsNoTracking()
                .Where(lm => lm.UserId == userId && !lm.Lab.IsDeleted)
                .OrderBy(lm => lm.Lab.Name)
                .Select(lm => new LabListItemDto
                {
                    Id = lm.LabId,
                    Name = lm.Lab.Name,
                    Description = lm.Lab.Description,
                    IsRestricted = lm.Lab.IsRestricted,
                    MyRole = lm.Role,
                    MemberCount = lm.Lab.Members.Count,
                    CreatedOn = lm.Lab.CreatedOn
                })
                .ToListAsync();

        public async Task<int> CreateAsync(string userId, CreateLabDto dto)
        {
            var lab = new Lab
            {
                Name = dto.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                IsRestricted = dto.IsRestricted
            };

            lab.Members.Add(new LabMember
            {
                UserId = userId,
                Role = LabRole.Owner
            });

            this.dbContext.Labs.Add(lab);
            await this.dbContext.SaveChangesAsync();

            return lab.Id;
        }

        public async Task<ServiceResult<LabDetailsDto>> GetDetailsAsync(int labId, string userId)
        {
            var myRole = await this.GetRoleAsync(labId, userId);

            if (myRole == null)
            {
                // Non-members don't even learn that the lab exists.
                return ServiceResult<LabDetailsDto>.NotFound(LabNotFound);
            }

            var lab = await this.dbContext.Labs
                .AsNoTracking()
                .FirstAsync(l => l.Id == labId);

            var members = await this.dbContext.LabMembers
                .AsNoTracking()
                .Where(lm => lm.LabId == labId)
                .Select(lm => new
                {
                    lm.UserId,
                    lm.User.UserName,
                    lm.User.FirstName,
                    lm.User.LastName,
                    lm.Role,
                    lm.JoinedOn
                })
                .ToListAsync();

            var details = new LabDetailsDto
            {
                Id = lab.Id,
                Name = lab.Name,
                Description = lab.Description,
                IsRestricted = lab.IsRestricted,
                CreatedOn = lab.CreatedOn,
                MyRole = myRole.Value,
                CanInvite = LabPermissions.CanInvite(myRole.Value),
                CanManageSectors = LabPermissions.CanManageSectors(myRole.Value),
                CanDeleteItems = LabPermissions.CanDeleteItems(myRole.Value, lab.IsRestricted),
                CanManageAutoBuy = LabPermissions.CanManageAutoBuy(myRole.Value),
                CanDeleteLab = LabPermissions.CanDeleteLab(myRole.Value),
                CanLeave = LabPermissions.CanLeave(myRole.Value, members.Count(m => m.Role == LabRole.Owner)),
                Members = members
                    .OrderByDescending(m => m.Role)
                    .ThenBy(m => m.UserName)
                    .Select(m =>
                    {
                        var isSelf = m.UserId == userId;
                        return new LabMemberDto
                        {
                            UserId = m.UserId,
                            UserName = m.UserName!,
                            DisplayName = NameFormatter.DisplayName(m.FirstName, m.LastName, m.UserName!),
                            Role = m.Role,
                            JoinedOn = m.JoinedOn,
                            IsCurrentUser = isSelf,
                            AssignableRoles = LabPermissions.AssignableRoles(myRole.Value, m.Role, isSelf),
                            CanRemove = LabPermissions.CanRemove(myRole.Value, m.Role, isSelf)
                        };
                    })
                    .ToList()
            };

            if (!details.CanLeave)
            {
                details.LeaveBlockedReason = SoleOwnerCannotLeave;
            }

            if (details.CanInvite)
            {
                details.PendingInvitations = await this.dbContext.LabInvitations
                    .AsNoTracking()
                    .Where(i => i.LabId == labId && i.Status == InvitationStatus.Pending)
                    .OrderByDescending(i => i.CreatedOn)
                    .Select(i => new PendingInvitationDto
                    {
                        Id = i.Id,
                        UserName = i.InvitedUser.UserName!,
                        InvitedByUserName = i.InvitedBy.UserName!,
                        CreatedOn = i.CreatedOn
                    })
                    .ToListAsync();
            }

            return ServiceResult<LabDetailsDto>.Success(details);
        }

        public async Task<ServiceResult<PendingInvitationDto>> InviteAsync(int labId, string actorId, string userName)
        {
            var actorRole = await this.GetRoleAsync(labId, actorId);

            if (actorRole == null)
            {
                return ServiceResult<PendingInvitationDto>.NotFound(LabNotFound);
            }

            if (!LabPermissions.CanInvite(actorRole.Value))
            {
                return ServiceResult<PendingInvitationDto>.Forbidden("Only owners and admins can invite people.");
            }

            var invitedUser = await this.userManager.FindByNameAsync(userName.Trim());

            if (invitedUser == null)
            {
                return ServiceResult<PendingInvitationDto>.Invalid(
                    $"There is no user with the username '{userName.Trim()}'.", nameof(InviteUserDto.UserName));
            }

            var isMember = await this.dbContext.LabMembers
                .AnyAsync(lm => lm.LabId == labId && lm.UserId == invitedUser.Id);

            if (isMember)
            {
                return ServiceResult<PendingInvitationDto>.Invalid(
                    $"{invitedUser.UserName} is already a member of this lab.", nameof(InviteUserDto.UserName));
            }

            var hasPendingInvitation = await this.dbContext.LabInvitations
                .AnyAsync(i => i.LabId == labId
                    && i.InvitedUserId == invitedUser.Id
                    && i.Status == InvitationStatus.Pending);

            if (hasPendingInvitation)
            {
                return ServiceResult<PendingInvitationDto>.Invalid(
                    $"{invitedUser.UserName} already has a pending invitation to this lab.", nameof(InviteUserDto.UserName));
            }

            var labName = await this.dbContext.Labs
                .Where(l => l.Id == labId)
                .Select(l => l.Name)
                .FirstAsync();

            var actor = await this.userManager.FindByIdAsync(actorId);

            var invitation = new LabInvitation
            {
                LabId = labId,
                InvitedUserId = invitedUser.Id,
                InvitedById = actorId
            };

            // Saved together with the invitation in one SaveChanges call.
            this.dbContext.Notifications.Add(new Notification
            {
                UserId = invitedUser.Id,
                Type = NotificationType.LabInvitation,
                LabId = labId,
                Message = $"You have been invited to join {labName} by {actor!.UserName}!",
                LabInvitation = invitation
            });

            await this.dbContext.SaveChangesAsync();

            return ServiceResult<PendingInvitationDto>.Success(new PendingInvitationDto
            {
                Id = invitation.Id,
                UserName = invitedUser.UserName!,
                InvitedByUserName = actor.UserName!,
                CreatedOn = invitation.CreatedOn
            });
        }

        public async Task<ServiceResult> CancelInvitationAsync(int labId, int invitationId, string actorId)
        {
            var actorRole = await this.GetRoleAsync(labId, actorId);

            if (actorRole == null)
            {
                return ServiceResult.NotFound(LabNotFound);
            }

            if (!LabPermissions.CanInvite(actorRole.Value))
            {
                return ServiceResult.Forbidden("Only owners and admins can cancel invitations.");
            }

            var invitation = await this.dbContext.LabInvitations
                .FirstOrDefaultAsync(i => i.Id == invitationId && i.LabId == labId);

            if (invitation == null || invitation.Status != InvitationStatus.Pending)
            {
                return ServiceResult.NotFound("Invitation not found or already answered.");
            }

            invitation.Status = InvitationStatus.Cancelled;
            invitation.RespondedOn = DateTime.UtcNow;

            // The invited user no longer needs to see it.
            var notifications = await this.dbContext.Notifications
                .Where(n => n.LabInvitationId == invitationId)
                .ToListAsync();
            this.dbContext.Notifications.RemoveRange(notifications);

            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> ChangeRoleAsync(int labId, string targetUserId, LabRole newRole, string actorId)
        {
            var actorRole = await this.GetRoleAsync(labId, actorId);

            if (actorRole == null)
            {
                return ServiceResult.NotFound(LabNotFound);
            }

            var target = await this.dbContext.LabMembers
                .FirstOrDefaultAsync(lm => lm.LabId == labId && lm.UserId == targetUserId);

            if (target == null)
            {
                return ServiceResult.NotFound("This user is not a member of the lab.");
            }

            var isSelf = targetUserId == actorId;

            if (!LabPermissions.CanChangeRole(actorRole.Value, target.Role, newRole, isSelf))
            {
                return ServiceResult.Forbidden(isSelf
                    ? "You can't change your own role."
                    : "You don't have permission to give this role to this member.");
            }

            target.Role = newRole;
            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> RemoveMemberAsync(int labId, string targetUserId, string actorId)
        {
            var actorRole = await this.GetRoleAsync(labId, actorId);

            if (actorRole == null)
            {
                return ServiceResult.NotFound(LabNotFound);
            }

            var target = await this.dbContext.LabMembers
                .FirstOrDefaultAsync(lm => lm.LabId == labId && lm.UserId == targetUserId);

            if (target == null)
            {
                return ServiceResult.NotFound("This user is not a member of the lab.");
            }

            var isSelf = targetUserId == actorId;

            if (!LabPermissions.CanRemove(actorRole.Value, target.Role, isSelf))
            {
                return ServiceResult.Forbidden(isSelf
                    ? "You can't remove yourself from the lab here."
                    : "You don't have permission to remove this member.");
            }

            this.dbContext.LabMembers.Remove(target);
            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> LeaveAsync(int labId, string userId)
        {
            var role = await this.GetRoleAsync(labId, userId);

            if (role == null)
            {
                return ServiceResult.NotFound(LabNotFound);
            }

            if (!LabPermissions.CanLeave(role.Value, await this.CountOwnersAsync(labId)))
            {
                return ServiceResult.Invalid(SoleOwnerCannotLeave);
            }

            var membership = await this.dbContext.LabMembers
                .FirstAsync(lm => lm.LabId == labId && lm.UserId == userId);

            this.dbContext.LabMembers.Remove(membership);
            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteAsync(int labId, string userId)
        {
            var role = await this.GetRoleAsync(labId, userId);

            if (role == null)
            {
                return ServiceResult.NotFound(LabNotFound);
            }

            if (!LabPermissions.CanDeleteLab(role.Value))
            {
                return ServiceResult.Forbidden("Only owners can delete a lab.");
            }

            // Soft delete: everything stays in the database, the lab just disappears for everyone.
            var lab = await this.dbContext.Labs.FirstAsync(l => l.Id == labId);
            lab.IsDeleted = true;
            lab.DeletedOn = DateTime.UtcNow;

            // Open invitations to a deleted lab make no sense any more.
            var pendingInvitations = await this.dbContext.LabInvitations
                .Where(i => i.LabId == labId && i.Status == InvitationStatus.Pending)
                .ToListAsync();

            foreach (var invitation in pendingInvitations)
            {
                invitation.Status = InvitationStatus.Cancelled;
                invitation.RespondedOn = DateTime.UtcNow;
            }

            var invitationIds = pendingInvitations.Select(i => i.Id).ToList();
            var invitationNotifications = await this.dbContext.Notifications
                .Where(n => n.LabInvitationId != null && invitationIds.Contains(n.LabInvitationId.Value))
                .ToListAsync();
            this.dbContext.Notifications.RemoveRange(invitationNotifications);

            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        private const string SoleOwnerCannotLeave =
            "You are the only owner. Make someone else an owner first, or delete the lab.";

        private Task<int> CountOwnersAsync(int labId)
            => this.dbContext.LabMembers.CountAsync(lm => lm.LabId == labId && lm.Role == LabRole.Owner);

        private Task<LabRole?> GetRoleAsync(int labId, string userId)
            => this.dbContext.GetLabRoleAsync(labId, userId);
    }
}
