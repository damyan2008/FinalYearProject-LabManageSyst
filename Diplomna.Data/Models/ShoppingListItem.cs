using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// An entry in a lab's "To Buy" list. Buying it adds its units to the item with the same name
    /// in its sector (or creates that item).
    /// </summary>
    public class ShoppingListItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(ShoppingListItemNameMaxLength)]
        public string Name { get; set; } = null!;

        [MaxLength(ItemDescriptionMaxLength)]
        public string? Description { get; set; }

        [MaxLength(ItemBrandMaxLength)]
        public string? Brand { get; set; }

        [MaxLength(ItemImageUrlMaxLength)]
        public string? ImageUrl { get; set; }

        [Range(ShoppingListItemQuantityMin, int.MaxValue)]
        public int Quantity { get; set; } = 1;

        [Column(TypeName = DecimalColumnType)]
        public decimal UnitPrice { get; set; }

        /// <summary>
        /// Bought entries leave the list. Reverting the purchase sets this back to false.
        /// </summary>
        public bool IsPurchased { get; set; }

        /// <summary>
        /// Removed from the list without buying (soft delete, purchases may still point to it).
        /// </summary>
        public bool IsRemoved { get; set; }

        public DateTime AddedOn { get; set; } = DateTime.UtcNow;

        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public int SectorId { get; set; }

        public Sector Sector { get; set; } = null!;

        public string AddedById { get; set; } = null!;

        public ApplicationUser AddedBy { get; set; } = null!;

        public decimal TotalPrice
            => this.UnitPrice * this.Quantity;
    }
}
