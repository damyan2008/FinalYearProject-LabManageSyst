using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.DTOs.AutoBuy
{
    /// <summary>
    /// The "Add autobuy" form.
    /// </summary>
    public class CreateAutoBuyDto
    {
        [Required]
        public int? SectorId { get; set; }

        [MaxLength(AutoBuyNameMaxLength)]
        public string? Name { get; set; }

        [Required]
        public AutoBuyFrequency? Frequency { get; set; }

        /// <summary>
        /// Required for weekly settings.
        /// </summary>
        public DayOfWeek? DayOfWeek { get; set; }

        /// <summary>
        /// Required for monthly settings.
        /// </summary>
        [Range(1, 31, ErrorMessage = "Choose a day between 1 and 31.")]
        public int? DayOfMonth { get; set; }

        /// <summary>
        /// "HH:mm", local time in <see cref="TimeZone"/>.
        /// </summary>
        [Required(ErrorMessage = "Choose a time.")]
        [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Use a time like 09:00.")]
        public string Time { get; set; } = null!;

        /// <summary>
        /// The browser's IANA time zone, e.g. "Europe/Sofia".
        /// </summary>
        [Required]
        [MaxLength(AutoBuyTimeZoneMaxLength)]
        public string TimeZone { get; set; } = null!;

        [Required]
        [MinLength(1, ErrorMessage = "Select at least one item.")]
        [MaxLength(AutoBuyMaxItems)]
        public List<AutoBuyItemSelectionDto> Items { get; set; } = new List<AutoBuyItemSelectionDto>();
    }

    public class AutoBuyItemSelectionDto
    {
        public int ItemId { get; set; }

        /// <summary>
        /// Pieces that were unticked: the setting never replaces them.
        /// </summary>
        public List<int> ExcludedUnitIds { get; set; } = new List<int>();
    }
}
