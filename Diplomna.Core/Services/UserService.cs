using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Users;
using Diplomna.Data;
using Diplomna.Data.Models;
using Diplomna.Data.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;
        private readonly UserManager<ApplicationUser> userManager;

        public UserService(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
        {
            this.dbContext = dbContext;
            this.userManager = userManager;
        }

        public async Task<ServiceResult<List<UserSuggestionDto>>> SearchInvitableAsync(int labId, string actorId, string query)
        {
            var actorRole = await this.dbContext.GetLabRoleAsync(labId, actorId);

            if (actorRole == null)
            {
                return ServiceResult<List<UserSuggestionDto>>.NotFound("Lab not found.");
            }

            if (!LabPermissions.CanInvite(actorRole.Value))
            {
                return ServiceResult<List<UserSuggestionDto>>.Forbidden("Only owners and admins can invite people.");
            }

            if (string.IsNullOrWhiteSpace(query))
            {
                return ServiceResult<List<UserSuggestionDto>>.Success(new List<UserSuggestionDto>());
            }

            // Usernames are unique and stored normalized (upper-case), so this is a case-insensitive prefix match.
            var normalizedQuery = this.userManager.NormalizeName(query.Trim());

            var users = await this.dbContext.Users
                .AsNoTracking()
                .Where(u => u.NormalizedUserName!.StartsWith(normalizedQuery))
                .Where(u => !u.LabMemberships.Any(lm => lm.LabId == labId))
                .Where(u => !this.dbContext.LabInvitations.Any(i =>
                    i.LabId == labId && i.InvitedUserId == u.Id && i.Status == InvitationStatus.Pending))
                .OrderBy(u => u.UserName)
                .Take(UserSearchMaxResults)
                .Select(u => new { u.Id, u.UserName, u.FirstName, u.LastName })
                .ToListAsync();

            var suggestions = users
                .Select(u => new UserSuggestionDto
                {
                    Id = u.Id,
                    UserName = u.UserName!,
                    DisplayName = NameFormatter.DisplayName(u.FirstName, u.LastName, u.UserName!)
                })
                .ToList();

            return ServiceResult<List<UserSuggestionDto>>.Success(suggestions);
        }
    }
}
