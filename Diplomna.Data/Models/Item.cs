using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// A kind of item in a sector (e.g. "Beaker 250 ml"). The physical pieces are its <see cref="Units"/>;
    /// the quantity is the number of units that are not Broken or Unusable.
    /// </summary>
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

        [MaxLength(ItemImageUrlMaxLength)]
        public string? ImageUrl { get; set; }

        /// <summary>
        /// Price of one unit.
        /// </summary>
        [Column(TypeName = DecimalColumnType)]
        public decimal Price { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Set when the item's details (name, description, image, price) are edited.
        /// </summary>
        public DateTime? ModifiedOn { get; set; }

        /// <summary>
        /// Items are soft-deleted so log entries and deletion requests keep pointing to a real row.
        /// </summary>
        public bool IsDeleted { get; set; }

        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public int SectorId { get; set; }

        public Sector Sector { get; set; } = null!;

        public ICollection<ItemUnit> Units { get; set; } = new HashSet<ItemUnit>();

        public ICollection<ItemLog> Logs { get; set; } = new HashSet<ItemLog>();

        public ICollection<DeletionRequest> DeletionRequests { get; set; } = new HashSet<DeletionRequest>();
    }
}
