using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Notifications
{
    /// <summary>
    /// What the invited user sees in the Accept / Decline dialog.
    /// </summary>
    public class InvitationDto
    {
        public int Id { get; set; }

        public InvitationStatus Status { get; set; }

        public int LabId { get; set; }

        public string LabName { get; set; } = null!;

        public string? LabDescription { get; set; }

        public bool LabIsRestricted { get; set; }

        public int LabMemberCount { get; set; }

        public string InvitedByUserName { get; set; } = null!;

        public string InvitedByDisplayName { get; set; } = null!;

        public DateTime CreatedOn { get; set; }
    }
}
