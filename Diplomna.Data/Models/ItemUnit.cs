using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// One physical piece of an item, with its own condition.
    /// </summary>
    public class ItemUnit
    {
        [Key]
        public int Id { get; set; }

        public ItemCondition Condition { get; set; } = ItemCondition.New;

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Set the first time the condition is changed. A bought unit whose condition was changed
        /// can no longer be reverted.
        /// </summary>
        public DateTime? ConditionChangedOn { get; set; }

        /// <summary>
        /// Soft delete: the piece was removed from the lab but is kept in the database.
        /// A bought piece that was deleted can no longer be reverted.
        /// </summary>
        public bool IsDeleted { get; set; }

        public DateTime? DeletedOn { get; set; }

        public int ItemId { get; set; }

        public Item Item { get; set; } = null!;

        /// <summary>
        /// The purchase line that created this unit (null when it was added directly).
        /// </summary>
        public int? PurchaseLineId { get; set; }

        public PurchaseLine? PurchaseLine { get; set; }

        /// <summary>
        /// Set when an autobuy replaced this piece with a new one (the piece is then soft-deleted).
        /// </summary>
        public int? ReplacedByPurchaseLineId { get; set; }

        public PurchaseLine? ReplacedByPurchaseLine { get; set; }
    }
}
