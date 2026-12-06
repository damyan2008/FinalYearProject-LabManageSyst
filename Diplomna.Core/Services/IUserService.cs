using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Users;

namespace Diplomna.Core.Services
{
    public interface IUserService
    {
        /// <summary>
        /// Usernames starting with <paramref name="query"/> that can still be invited to the lab
        /// (not a member, no pending invitation). Only owners/admins of the lab may search.
        /// </summary>
        Task<ServiceResult<List<UserSuggestionDto>>> SearchInvitableAsync(int labId, string actorId, string query);
    }
}
