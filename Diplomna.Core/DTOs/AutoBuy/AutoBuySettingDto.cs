using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.AutoBuy
{
    /// <summary>
    /// One autobuy setting in the panel next to the to-buy list.
    /// </summary>
    public class AutoBuySettingDto
    {
        public int Id { get; set; }

        /// <summary>
        /// The name given to it, or its item names when it has none.
        /// </summary>
        public string DisplayName { get; set; } = null!;

        public string? Name { get; set; }

        public int SectorId { get; set; }

        public string SectorName { get; set; } = null!;

        public AutoBuyFrequency Frequency { get; set; }

        public DayOfWeek? DayOfWeek { get; set; }

        public int? DayOfMonth { get; set; }

        /// <summary>
        /// "HH:mm" in <see cref="TimeZone"/>.
        /// </summary>
        public string Time { get; set; } = null!;

        public string TimeZone { get; set; } = null!;

        /// <summary>
        /// "Every Monday at 09:00".
        /// </summary>
        public string ScheduleText { get; set; } = null!;

        /// <summary>
        /// Pending (waiting for approval) or Active.
        /// </summary>
        public AutoBuySettingStatus Status { get; set; }

        public DateTime? NextRunOn { get; set; }

        public DateTime? LastRunOn { get; set; }

        public string CreatedByUserName { get; set; } = null!;

        public DateTime CreatedOn { get; set; }

        public bool IsMine { get; set; }

        /// <summary>
        /// Whether the viewer may remove it (directly, or by asking the admins).
        /// </summary>
        public bool CanRemove { get; set; }

        /// <summary>
        /// True when removing only sends a request to the owners and admins.
        /// </summary>
        public bool RemoveNeedsApproval { get; set; }

        /// <summary>
        /// A request to remove it is waiting for an answer.
        /// </summary>
        public bool RemovalRequested { get; set; }

        public List<AutoBuySettingItemDto> Items { get; set; } = new List<AutoBuySettingItemDto>();
    }

    public class AutoBuySettingItemDto
    {
        public int ItemId { get; set; }

        public string Name { get; set; } = null!;

        public string? ImageUrl { get; set; }

        /// <summary>
        /// All current pieces of the item.
        /// </summary>
        public int TotalUnits { get; set; }

        /// <summary>
        /// Pieces unticked in this setting.
        /// </summary>
        public int ExcludedUnits { get; set; }

        /// <summary>
        /// Covered pieces that are not New: what would be replaced if it ran now.
        /// </summary>
        public int DueUnits { get; set; }
    }
}
