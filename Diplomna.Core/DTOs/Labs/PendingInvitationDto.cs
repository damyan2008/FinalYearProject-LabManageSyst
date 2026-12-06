namespace Diplomna.Core.DTOs.Labs
{
    /// <summary>
    /// An invitation that has been sent but not answered yet (seen by the lab's admins/owners).
    /// </summary>
    public class PendingInvitationDto
    {
        public int Id { get; set; }

        public string UserName { get; set; } = null!;

        public string InvitedByUserName { get; set; } = null!;

        public DateTime CreatedOn { get; set; }
    }
}
