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

        /// <summary>
        /// Filled when <see cref="Type"/> is LabInvitation.
        /// </summary>
        public InvitationDto? Invitation { get; set; }

        /// <summary>
        /// Filled when <see cref="Type"/> is Purchase.
        /// </summary>
        public PurchaseInfoDto? Purchase { get; set; }
    }
}
