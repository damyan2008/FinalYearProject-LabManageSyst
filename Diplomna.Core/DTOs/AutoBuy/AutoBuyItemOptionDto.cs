using Diplomna.Core.DTOs.Items;

namespace Diplomna.Core.DTOs.AutoBuy
{
    /// <summary>
    /// An item of the sector, with its pieces, for the "Add autobuy" form.
    /// </summary>
    public class AutoBuyItemOptionDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string? ImageUrl { get; set; }

        public decimal Price { get; set; }

        public List<ItemUnitDto> Units { get; set; } = new List<ItemUnitDto>();
    }
}
