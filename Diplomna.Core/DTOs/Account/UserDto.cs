using Diplomna.Core.Common;
using Diplomna.Data.Models;

namespace Diplomna.Core.DTOs.Account
{
    /// <summary>
    /// The currently logged-in user, as the frontend sees it.
    /// </summary>
    public class UserDto
    {
        public string Id { get; set; } = null!;

        public string UserName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        public string DisplayName
            => NameFormatter.DisplayName(this.FirstName, this.LastName, this.UserName);

        public static UserDto FromUser(ApplicationUser user)
            => new UserDto
            {
                Id = user.Id,
                UserName = user.UserName!,
                Email = user.Email!,
                FirstName = user.FirstName,
                LastName = user.LastName
            };
    }
}
