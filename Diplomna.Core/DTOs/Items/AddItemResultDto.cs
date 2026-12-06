namespace Diplomna.Core.DTOs.Items
{
    public class AddItemResultDto
    {
        public int ItemId { get; set; }

        public string ItemName { get; set; } = null!;

        public int AddedUnits { get; set; }

        /// <summary>
        /// True when the units were added to an existing item with the same name.
        /// </summary>
        public bool Merged { get; set; }
    }
}
