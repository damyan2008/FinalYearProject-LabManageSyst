using System.ComponentModel.DataAnnotations;

namespace Diplomna.Core.DTOs.ShoppingList
{
    public class BuyDto
    {
        /// <summary>
        /// The to-buy entries to buy in one go ("Buy" sends one id, "Buy selected" several).
        /// </summary>
        [Required]
        [MinLength(1, ErrorMessage = "Select at least one item to buy.")]
        [MaxLength(200)]
        public List<int> EntryIds { get; set; } = new List<int>();
    }
}
