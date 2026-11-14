using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// An entry in a lab's "To Buy" list. It can point to an existing item
    /// (restocking) or be a brand new item that is not in the inventory yet.
    /// </summary>
    public class ShoppingListItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(ShoppingListItemNameMaxLength)]
        public string Name { get; set; } = null!;

        [Range(ShoppingListItemQuantityMin, int.MaxValue)]
        public int Quantity { get; set; } = 1;

        [Column(TypeName = DecimalColumnType)]
        public decimal UnitPrice { get; set; }

        public bool IsPurchased { get; set; }

        public DateTime AddedOn { get; set; } = DateTime.UtcNow;

        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public int? ItemId { get; set; }

        public Item? Item { get; set; }

        public string AddedById { get; set; } = null!;

        public ApplicationUser AddedBy { get; set; } = null!;

        public decimal TotalPrice
            => this.UnitPrice * this.Quantity;
    }
}
