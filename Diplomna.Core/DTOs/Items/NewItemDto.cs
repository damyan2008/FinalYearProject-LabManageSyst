using System.ComponentModel.DataAnnotations;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.DTOs.Items
{
    /// <summary>
    /// The "Add item" form. Used both for adding straight to a sector and for adding to the to-buy list.
    /// There is no condition field: new units are always New.
    /// </summary>
    public class NewItemDto
    {
        [Required]
        public int? SectorId { get; set; }

        [Required]
        [StringLength(ItemNameMaxLength, MinimumLength = ItemNameMinLength)]
        public string Name { get; set; } = null!;

        [MaxLength(ItemDescriptionMaxLength)]
        public string? Description { get; set; }

        [MaxLength(ItemBrandMaxLength)]
        public string? Brand { get; set; }

        [Range(ItemQuantityMin, ItemQuantityMax)]
        public int Quantity { get; set; } = 1;

        /// <summary>
        /// Price of one unit.
        /// </summary>
        [Range(0, ItemPriceMax)]
        public decimal Price { get; set; }

        /// <summary>
        /// A URL returned by the image upload endpoint, or null.
        /// </summary>
        [RegularExpression(UploadedImageUrlPattern, ErrorMessage = "Upload the image again.")]
        public string? ImageUrl { get; set; }
    }
}
