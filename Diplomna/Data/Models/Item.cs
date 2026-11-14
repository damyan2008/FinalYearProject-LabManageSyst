using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    public class Item
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(ItemNameMaxLength)]
        public string Name { get; set; } = null!;

        [MaxLength(ItemDescriptionMaxLength)]
        public string? Description { get; set; }

        [MaxLength(ItemBrandMaxLength)]
        public string? Brand { get; set; }

        [Range(ItemQuantityMin, int.MaxValue)]
        public int Quantity { get; set; }

        [MaxLength(ItemImageUrlMaxLength)]
        public string? ImageUrl { get; set; }

        [Column(TypeName = DecimalColumnType)]
        public decimal Price { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Items are soft-deleted so log entries and deletion requests keep pointing to a real row.
        /// </summary>
        public bool IsDeleted { get; set; }

        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public ICollection<ItemLog> Logs { get; set; } = new HashSet<ItemLog>();

        public ICollection<DeletionRequest> DeletionRequests { get; set; } = new HashSet<DeletionRequest>();

        public decimal TotalValue
            => this.Price * this.Quantity;
    }
}
