using System.ComponentModel.DataAnnotations;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// A part of a lab used to organise items (e.g. "Chemicals", "Glassware").
    /// Every lab member can see every sector.
    /// </summary>
    public class Sector
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(SectorNameMaxLength)]
        public string Name { get; set; } = null!;

        [MaxLength(SectorDescriptionMaxLength)]
        public string? Description { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Soft delete: a removed sector (and its items / to-buy entries) is hidden but stays in the database.
        /// </summary>
        public bool IsDeleted { get; set; }

        public DateTime? DeletedOn { get; set; }

        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public ICollection<Item> Items { get; set; } = new HashSet<Item>();

        public ICollection<ShoppingListItem> ShoppingListItems { get; set; } = new HashSet<ShoppingListItem>();
    }
}
