using Diplomna.Core.Common;

namespace Diplomna.Core.Services
{
    /// <summary>
    /// The invited user's side: answering an invitation.
    /// </summary>
    public interface IInvitationService
    {
        /// <summary>
        /// Adds the user to the lab as a regular member. Returns the lab id.
        /// </summary>
        Task<ServiceResult<int>> AcceptAsync(int invitationId, string userId);

        Task<ServiceResult> DeclineAsync(int invitationId, string userId);
    }
}
