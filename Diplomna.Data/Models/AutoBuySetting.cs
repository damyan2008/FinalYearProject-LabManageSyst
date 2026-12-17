using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// Replaces the worn pieces of some items of one sector on a schedule (every week or every month, at a set time).
    /// When it runs, every selected piece that is not New is removed and a New piece is bought in its place.
    /// </summary>
    public class AutoBuySetting
    {
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Optional label shown in the list and the calendar.
        /// </summary>
        [MaxLength(AutoBuyNameMaxLength)]
        public string? Name { get; set; }

        public AutoBuyFrequency Frequency { get; set; }

        /// <summary>
        /// Set for <see cref="AutoBuyFrequency.Weekly"/>.
        /// </summary>
        public DayOfWeek? DayOfWeek { get; set; }

        /// <summary>
        /// 1-31, set for <see cref="AutoBuyFrequency.Monthly"/>. In shorter months it runs on the last day.
        /// </summary>
        public int? DayOfMonth { get; set; }

        /// <summary>
        /// Local time of day in <see cref="TimeZoneId"/>.
        /// </summary>
        public TimeOnly TimeOfDay { get; set; }

        /// <summary>
        /// IANA time zone of the person who made the setting (e.g. "Europe/Sofia").
        /// </summary>
        [Required]
        [MaxLength(AutoBuyTimeZoneMaxLength)]
        public string TimeZoneId { get; set; } = null!;

        public AutoBuySettingStatus Status { get; set; } = AutoBuySettingStatus.Pending;

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it became active (right away for owners and admins, on approval for members).
        /// </summary>
        public DateTime? ActivatedOn { get; set; }

        /// <summary>
        /// UTC time of the next run. Only set while the setting is active.
        /// </summary>
        public DateTime? NextRunOn { get; set; }

        public DateTime? LastRunOn { get; set; }

        public DateTime? RemovedOn { get; set; }

        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public int SectorId { get; set; }

        public Sector Sector { get; set; } = null!;

        public string CreatedById { get; set; } = null!;

        public ApplicationUser CreatedBy { get; set; } = null!;

        public ICollection<AutoBuySettingItem> Items { get; set; } = new HashSet<AutoBuySettingItem>();

        public ICollection<AutoBuyRequest> Requests { get; set; } = new HashSet<AutoBuyRequest>();
    }
}
