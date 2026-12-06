using System.Security.Claims;

namespace Diplomna.API.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>
        /// The logged-in user's id (only call this in [Authorize] actions).
        /// </summary>
        public static string GetUserId(this ClaimsPrincipal user)
            => user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("The user is not logged in.");
    }
}
