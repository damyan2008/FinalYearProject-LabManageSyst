namespace Diplomna.Core.DTOs.ShoppingList
{
    /// <summary>
    /// One row in the lab's to-buy list.
    /// </summary>
    public class ShoppingListEntryDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public string? Brand { get; set; }

        public string? ImageUrl { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal TotalPrice { get; set; }

        public int SectorId { get; set; }

        public string SectorName { get; set; } = null!;

        public string AddedByUserName { get; set; } = null!;

        public DateTime AddedOn { get; set; }
    }
}
