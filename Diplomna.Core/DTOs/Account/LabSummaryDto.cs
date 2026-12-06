namespace Diplomna.Core.DTOs.Account
{
    /// <summary>
    /// A short view of a lab the user is a member of.
    /// </summary>
    public class LabSummaryDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public bool IsRestricted { get; set; }

        public string Role { get; set; } = null!;

        public DateTime JoinedOn { get; set; }
    }
}
