using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Labs
{
    /// <summary>
    /// One row in the "My labs" list.
    /// </summary>
    public class LabListItemDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public bool IsRestricted { get; set; }

        public LabRole MyRole { get; set; }

        public int MemberCount { get; set; }

        public DateTime CreatedOn { get; set; }
    }
}
