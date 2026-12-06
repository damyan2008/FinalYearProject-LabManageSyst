using System.ComponentModel.DataAnnotations;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.DTOs.Labs
{
    public class CreateLabDto
    {
        [Required]
        [StringLength(LabNameMaxLength, MinimumLength = LabNameMinLength)]
        public string Name { get; set; } = null!;

        [MaxLength(LabDescriptionMaxLength)]
        public string? Description { get; set; }

        public bool IsRestricted { get; set; }
    }
}
