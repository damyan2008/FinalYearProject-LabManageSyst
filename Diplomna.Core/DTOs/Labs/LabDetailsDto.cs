using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Labs
{
    public class LabDetailsDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public bool IsRestricted { get; set; }

        public DateTime CreatedOn { get; set; }

        /// <summary>
        /// The role of the user who is looking at the lab.
        /// </summary>
        public LabRole MyRole { get; set; }

        public bool CanInvite { get; set; }

        public bool CanManageSectors { get; set; }

        public bool CanDeleteItems { get; set; }

        /// <summary>
        /// Adds and removes autobuy settings without asking anyone (owners and admins).
        /// </summary>
        public bool CanManageAutoBuy { get; set; }

        public bool CanDeleteLab { get; set; }

        public bool CanLeave { get; set; }

        /// <summary>
        /// Why the user can't leave (only set when <see cref="CanLeave"/> is false).
        /// </summary>
        public string? LeaveBlockedReason { get; set; }

        public List<LabMemberDto> Members { get; set; } = new List<LabMemberDto>();

        /// <summary>
        /// Only filled for users who can invite.
        /// </summary>
        public List<PendingInvitationDto> PendingInvitations { get; set; } = new List<PendingInvitationDto>();
    }
}
