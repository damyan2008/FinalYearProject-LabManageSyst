using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Labs;
using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.Services
{
    public interface ILabService
    {
        Task<List<LabListItemDto>> GetMyLabsAsync(string userId);

        /// <summary>
        /// Creates the lab and makes the creator its Owner. Returns the new lab's id.
        /// </summary>
        Task<int> CreateAsync(string userId, CreateLabDto dto);

        Task<ServiceResult<LabDetailsDto>> GetDetailsAsync(int labId, string userId);

        Task<ServiceResult<PendingInvitationDto>> InviteAsync(int labId, string actorId, string userName);

        Task<ServiceResult> CancelInvitationAsync(int labId, int invitationId, string actorId);

        Task<ServiceResult> ChangeRoleAsync(int labId, string targetUserId, LabRole newRole, string actorId);

        Task<ServiceResult> RemoveMemberAsync(int labId, string targetUserId, string actorId);

        /// <summary>
        /// The user leaves the lab. The last remaining owner can't leave.
        /// </summary>
        Task<ServiceResult> LeaveAsync(int labId, string userId);

        /// <summary>
        /// Soft-deletes the lab (owners only).
        /// </summary>
        Task<ServiceResult> DeleteAsync(int labId, string userId);
    }
}
