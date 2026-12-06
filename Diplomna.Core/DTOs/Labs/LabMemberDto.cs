using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Labs
{
    public class LabMemberDto
    {
        public string UserId { get; set; } = null!;

        public string UserName { get; set; } = null!;

        public string DisplayName { get; set; } = null!;

        public LabRole Role { get; set; }

        public DateTime JoinedOn { get; set; }

        public bool IsCurrentUser { get; set; }

        /// <summary>
        /// Roles the current user is allowed to give this member. Empty = role can't be changed.
        /// </summary>
        public IReadOnlyList<LabRole> AssignableRoles { get; set; } = Array.Empty<LabRole>();

        public bool CanRemove { get; set; }
    }
}
