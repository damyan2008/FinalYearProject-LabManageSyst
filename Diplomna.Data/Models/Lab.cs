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

        /// <summary>
        /// Soft delete: a deleted lab is hidden from everyone but stays in the database.
        /// </summary>
        public bool IsDeleted { get; set; }

        public DateTime? DeletedOn { get; set; }

        public ICollection<LabMember> Members { get; set; } = new HashSet<LabMember>();

        public ICollection<Sector> Sectors { get; set; } = new HashSet<Sector>();

        public ICollection<Purchase> Purchases { get; set; } = new HashSet<Purchase>();

        public ICollection<LabInvitation> Invitations { get; set; } = new HashSet<LabInvitation>();

        public ICollection<Item> Items { get; set; } = new HashSet<Item>();

        public ICollection<ShoppingListItem> ShoppingListItems { get; set; } = new HashSet<ShoppingListItem>();

        public ICollection<ItemLog> ItemLogs { get; set; } = new HashSet<ItemLog>();

        /// <summary>
        /// Total cost of everything on the "To Buy" list that is not purchased yet.
        /// Not stored in the database.
        /// </summary>
        public decimal ShoppingListTotal
            => this.ShoppingListItems
                .Where(s => !s.IsPurchased && !s.IsRemoved)
                .Sum(s => s.TotalPrice);
    }
}
