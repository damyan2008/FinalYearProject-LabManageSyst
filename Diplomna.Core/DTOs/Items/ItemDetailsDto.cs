using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Items
{
    /// <summary>
    /// An item with all its units, for the item dialog.
    /// </summary>
    public class ItemDetailsDto : ItemCardDto
    {
        public int SectorId { get; set; }

        public string SectorName { get; set; } = null!;

        public DateTime CreatedOn { get; set; }

        public List<ItemUnitDto> Units { get; set; } = new List<ItemUnitDto>();
    }

    public class ItemUnitDto
    {
        public int Id { get; set; }

        /// <summary>
        /// 1, 2, 3... in the order the units were added (just for display).
        /// </summary>
        public int Number { get; set; }

        public ItemCondition Condition { get; set; }

        public DateTime CreatedOn { get; set; }
    }
}
