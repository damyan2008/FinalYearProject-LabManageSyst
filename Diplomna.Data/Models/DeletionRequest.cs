using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// In restricted labs, regular members cannot delete items directly.
    /// They create a request that a lab administrator approves or rejects.
    /// </summary>
    public class DeletionRequest
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(DeletionRequestReasonMaxLength)]
        public string? Reason { get; set; }

        public DeletionRequestStatus Status { get; set; } = DeletionRequestStatus.Pending;

        public DateTime RequestedOn { get; set; } = DateTime.UtcNow;

        public DateTime? ReviewedOn { get; set; }

        public int ItemId { get; set; }

        public Item Item { get; set; } = null!;

        public string RequestedById { get; set; } = null!;

        public ApplicationUser RequestedBy { get; set; } = null!;

        public string? ReviewedById { get; set; }

        public ApplicationUser? ReviewedBy { get; set; }
    }
}
