using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Notifications
{
    public class NotificationDto
    {
        public int Id { get; set; }

        public NotificationType Type { get; set; }

        public string Message { get; set; } = null!;

        public bool IsRead { get; set; }

        public DateTime CreatedOn { get; set; }

        public NotificationCategory Category { get; set; }

        /// <summary>
        /// Has a button that still does something: a pending invitation, an autobuy request the user
        /// can answer, or a purchase that can still be reverted.
        /// </summary>
        public bool NeedsAction { get; set; }

        /// <summary>
        /// The lab it is about (null for old plain-text notifications whose lab is unknown).
        /// </summary>
        public int? LabId { get; set; }

        public string? LabName { get; set; }

        /// <summary>
        /// Filled when <see cref="Type"/> is LabInvitation.
        /// </summary>
        public InvitationDto? Invitation { get; set; }

        /// <summary>
        /// Filled when <see cref="Type"/> is Purchase.
        /// </summary>
        public PurchaseInfoDto? Purchase { get; set; }

        /// <summary>
        /// Filled when <see cref="Type"/> is AutoBuyRequest.
        /// </summary>
        public AutoBuyRequestInfoDto? AutoBuyRequest { get; set; }
    }
}
