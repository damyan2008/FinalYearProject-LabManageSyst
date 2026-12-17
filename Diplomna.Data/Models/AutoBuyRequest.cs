using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// A regular member asking the lab's owners and admins to add or remove an autobuy setting.
    /// Any one of them can approve or reject it from their notifications.
    /// </summary>
    public class AutoBuyRequest
    {
        [Key]
        public int Id { get; set; }

        public AutoBuyRequestType Type { get; set; }

        public AutoBuyRequestStatus Status { get; set; } = AutoBuyRequestStatus.Pending;

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public DateTime? RespondedOn { get; set; }

        public int AutoBuySettingId { get; set; }

        public AutoBuySetting AutoBuySetting { get; set; } = null!;

        public string RequestedById { get; set; } = null!;

        public ApplicationUser RequestedBy { get; set; } = null!;

        public string? ReviewedById { get; set; }

        public ApplicationUser? ReviewedBy { get; set; }
    }
}
