using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.AutoBuy
{
    /// <summary>
    /// One planned run of a setting, for the calendar.
    /// </summary>
    public class AutoBuyRunDto
    {
        public int SettingId { get; set; }

        public string DisplayName { get; set; } = null!;

        public int SectorId { get; set; }

        public string SectorName { get; set; } = null!;

        public string ScheduleText { get; set; } = null!;

        public AutoBuySettingStatus Status { get; set; }

        public DateTime RunsOn { get; set; }

        public List<string> ItemNames { get; set; } = new List<string>();
    }
}
