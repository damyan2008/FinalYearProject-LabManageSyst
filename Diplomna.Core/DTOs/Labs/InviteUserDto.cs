using System.ComponentModel.DataAnnotations;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.DTOs.Labs
{
    public class InviteUserDto
    {
        [Required]
        [MaxLength(UserNameMaxLength)]
        public string UserName { get; set; } = null!;
    }
}
