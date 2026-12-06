using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Items
{
    /// <summary>
    /// One tile in a sector's item grid.
    /// </summary>
    public class ItemCardDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public string? ImageUrl { get; set; }

        public decimal Price { get; set; }

        /// <summary>
        /// Usable units (everything except Broken and Unusable).
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// All units, including Broken and Unusable ones.
        /// </summary>
        public int TotalUnits { get; set; }

        /// <summary>
        /// How many units are in each condition, best condition first. Conditions with 0 units are left out.
        /// </summary>
        public List<ConditionCountDto> Conditions { get; set; } = new List<ConditionCountDto>();
    }

    public class ConditionCountDto
    {
        public ItemCondition Condition { get; set; }

        public int Count { get; set; }
    }
}
