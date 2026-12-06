using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// One bought to-buy entry inside a <see cref="Purchase"/>.
    /// </summary>
    public class PurchaseLine
    {
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Snapshot of the name, for the notification and history.
        /// </summary>
        [Required]
        [MaxLength(ItemNameMaxLength)]
        public string ItemName { get; set; } = null!;

        public int Quantity { get; set; }

        [Column(TypeName = DecimalColumnType)]
        public decimal UnitPrice { get; set; }

        /// <summary>
        /// True when the item didn't exist yet and this purchase created it
        /// (reverting then hides the whole item instead of only removing the units).
        /// </summary>
        public bool CreatedItem { get; set; }

        public int PurchaseId { get; set; }

        public Purchase Purchase { get; set; } = null!;

        public int ShoppingListItemId { get; set; }

        public ShoppingListItem ShoppingListItem { get; set; } = null!;

        /// <summary>
        /// Nullable only because a reverted, newly created item is soft-deleted (hidden by the Item query filter).
        /// </summary>
        public int? ItemId { get; set; }

        public Item? Item { get; set; }

        public ICollection<ItemUnit> Units { get; set; } = new HashSet<ItemUnit>();
    }
}
