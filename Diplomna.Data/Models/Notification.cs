using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    public class Notification
    {
        [Key]
        public int Id { get; set; }

        public NotificationType Type { get; set; }

        /// <summary>
        /// The text shown to the user, stored as it was when the notification was created.
        /// </summary>
        [Required]
        [MaxLength(NotificationMessageMaxLength)]
        public string Message { get; set; } = null!;

        public bool IsRead { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public string UserId { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;

        /// <summary>
        /// The lab the notification is about (used to filter notifications by lab).
        /// </summary>
        public int? LabId { get; set; }

        public Lab? Lab { get; set; }

        public int? LabInvitationId { get; set; }

        public LabInvitation? LabInvitation { get; set; }

        public int? PurchaseId { get; set; }

        public Purchase? Purchase { get; set; }

        public int? AutoBuyRequestId { get; set; }

        public AutoBuyRequest? AutoBuyRequest { get; set; }
    }
}
