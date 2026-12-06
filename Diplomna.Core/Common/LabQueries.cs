using Diplomna.Data;
using Diplomna.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Common
{
    /// <summary>
    /// Shared lookups used by every lab-related service.
    /// </summary>
    public static class LabQueries
    {
        public const string LabNotFound = "Lab not found.";

        /// <summary>
        /// The user's role in the lab, or null if they aren't a member, the lab doesn't exist,
        /// or the lab was deleted. Every lab action starts with this check.
        /// </summary>
        public static Task<LabRole?> GetLabRoleAsync(this ApplicationDbContext dbContext, int labId, string userId)
            => dbContext.LabMembers
                .Where(lm => lm.LabId == labId && lm.UserId == userId && !lm.Lab.IsDeleted)
                .Select(lm => (LabRole?)lm.Role)
                .FirstOrDefaultAsync();

        /// <summary>
        /// Ids of the lab's owners and admins (they get purchase notifications).
        /// </summary>
        public static Task<List<string>> GetLabManagerIdsAsync(this ApplicationDbContext dbContext, int labId)
            => dbContext.LabMembers
                .Where(lm => lm.LabId == labId && lm.Role >= LabRole.Administrator)
                .Select(lm => lm.UserId)
                .ToListAsync();
    }
}
