using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Notifications
{
    /// <summary>
    /// The request behind an autobuy request notification, with whether the viewer can answer it.
    /// </summary>
    public class AutoBuyRequestInfoDto
    {
        public int Id { get; set; }

        public AutoBuyRequestType Type { get; set; }

        public AutoBuyRequestStatus Status { get; set; }

        public int LabId { get; set; }

        public string LabName { get; set; } = null!;

        public string SectorName { get; set; } = null!;

        public string SettingName { get; set; } = null!;

        public string ScheduleText { get; set; } = null!;

        public List<string> ItemNames { get; set; } = new List<string>();

        public string RequestedByUserName { get; set; } = null!;

        public string? ReviewedByUserName { get; set; }

        /// <summary>
        /// The viewer is an owner or admin of the lab and the request is still pending.
        /// </summary>
        public bool CanReview { get; set; }
    }
}
