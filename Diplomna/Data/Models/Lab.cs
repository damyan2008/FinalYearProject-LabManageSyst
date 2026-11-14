using System.ComponentModel.DataAnnotations;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    public class Lab
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(LabNameMaxLength)]
        public string Name { get; set; } = null!;

        [MaxLength(LabDescriptionMaxLength)]
        public string? Description { get; set; }

        /// <summary>
        /// Unrestricted lab: every member can delete items.
        /// Restricted lab: only administrators can delete items or approve deletion requests.
        /// </summary>
        public bool IsRestricted { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public ICollection<LabMember> Members { get; set; } = new HashSet<LabMember>();

        public ICollection<Item> Items { get; set; } = new HashSet<Item>();

        public ICollection<ShoppingListItem> ShoppingListItems { get; set; } = new HashSet<ShoppingListItem>();

        public ICollection<ItemLog> ItemLogs { get; set; } = new HashSet<ItemLog>();

        /// <summary>
        /// Total cost of everything on the "To Buy" list that is not purchased yet.
        /// Not stored in the database.
        /// </summary>
        public decimal ShoppingListTotal
            => this.ShoppingListItems
                .Where(s => !s.IsPurchased)
                .Sum(s => s.TotalPrice);
    }
}
