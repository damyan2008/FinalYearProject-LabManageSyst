using System.ComponentModel.DataAnnotations;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.DTOs.Account
{
    public class UpdateProfileDto
    {
        [MaxLength(UserFirstNameMaxLength)]
        public string? FirstName { get; set; }

        [MaxLength(UserLastNameMaxLength)]
        public string? LastName { get; set; }

        [Required]
        [StringLength(UserNameMaxLength, MinimumLength = UserNameMinLength)]
        public string UserName { get; set; } = null!;

        [Required]
        [EmailAddress]
        [MaxLength(UserEmailMaxLength)]
        public string Email { get; set; } = null!;
    }
}
