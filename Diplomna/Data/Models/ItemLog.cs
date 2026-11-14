using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// Records every addition or removal of an item: what, when and by whom.
    /// Old entries are meant to be cleared monthly (based on <see cref="Date"/>).
    /// </summary>
    public class ItemLog
    {
        [Key]
        public int Id { get; set; }

        public ItemLogAction Action { get; set; }

        /// <summary>
        /// Positive for additions, negative for removals.
        /// </summary>
        public int QuantityChange { get; set; }

        /// <summary>
        /// Snapshot of the item name at the time of the action.
        /// </summary>
        [Required]
        [MaxLength(ItemNameMaxLength)]
        public string ItemName { get; set; } = null!;

        public DateTime Date { get; set; } = DateTime.UtcNow;

        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public int? ItemId { get; set; }

        public Item? Item { get; set; }

        public string UserId { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;
    }
}
