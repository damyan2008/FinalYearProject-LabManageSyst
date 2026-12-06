using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// An invitation for a user to join a lab. The user becomes a member only after accepting it.
    /// </summary>
    public class LabInvitation
    {
        [Key]
        public int Id { get; set; }

        public InvitationStatus Status { get; set; } = InvitationStatus.Pending;

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public DateTime? RespondedOn { get; set; }

        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public string InvitedUserId { get; set; } = null!;

        public ApplicationUser InvitedUser { get; set; } = null!;

        public string InvitedById { get; set; } = null!;

        public ApplicationUser InvitedBy { get; set; } = null!;
    }
}
