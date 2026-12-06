using System.ComponentModel.DataAnnotations;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.DTOs.Sectors
{
    public class CreateSectorDto
    {
        [Required]
        [StringLength(SectorNameMaxLength, MinimumLength = SectorNameMinLength)]
        public string Name { get; set; } = null!;

        [MaxLength(SectorDescriptionMaxLength)]
        public string? Description { get; set; }
    }
}
