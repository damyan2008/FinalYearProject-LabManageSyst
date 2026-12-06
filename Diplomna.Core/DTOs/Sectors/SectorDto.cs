namespace Diplomna.Core.DTOs.Sectors
{
    public class SectorDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public int ItemCount { get; set; }

        /// <summary>
        /// Open to-buy entries in this sector (shown in the remove confirmation).
        /// </summary>
        public int ToBuyCount { get; set; }
    }
}
