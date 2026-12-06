using Diplomna.Data.Models.Enums;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// Mapping table between users and labs. The role is per lab,
    /// so a user can be an administrator in one lab and a member in another.
    /// </summary>
    public class LabMember
    {
        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public string UserId { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;

        public LabRole Role { get; set; } = LabRole.Member;

        public DateTime JoinedOn { get; set; } = DateTime.UtcNow;
    }
}
