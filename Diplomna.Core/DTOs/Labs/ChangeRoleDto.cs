using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Labs
{
    public class ChangeRoleDto
    {
        /// <summary>
        /// "Member", "Administrator" or "Owner".
        /// </summary>
        [Required]
        [EnumDataType(typeof(LabRole))]
        public LabRole? Role { get; set; }
    }
}
