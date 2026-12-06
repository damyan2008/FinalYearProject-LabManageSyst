namespace Diplomna.Core.DTOs.ShoppingList
{
    public class PurchaseResultDto
    {
        public int PurchaseId { get; set; }

        /// <summary>
        /// Number of to-buy entries that were bought.
        /// </summary>
        public int EntryCount { get; set; }

        /// <summary>
        /// Number of units added to the sectors.
        /// </summary>
        public int UnitCount { get; set; }

        public decimal TotalPrice { get; set; }
    }
}
