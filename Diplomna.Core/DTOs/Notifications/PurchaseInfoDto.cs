namespace Diplomna.Core.DTOs.Notifications
{
    /// <summary>
    /// The purchase behind a "bought" notification, with whether it can still be reverted.
    /// </summary>
    public class PurchaseInfoDto
    {
        public int Id { get; set; }

        public int LabId { get; set; }

        public string LabName { get; set; } = null!;

        public string BoughtByUserName { get; set; } = null!;

        public bool IsReverted { get; set; }

        /// <summary>
        /// Made by an autobuy setting (it replaced worn pieces; reverting brings the old ones back).
        /// </summary>
        public bool IsAutoBuy { get; set; }

        public string? RevertedByUserName { get; set; }

        public bool CanRevert { get; set; }

        /// <summary>
        /// Why the Revert button is disabled (only set when it can't be reverted and isn't already reverted).
        /// </summary>
        public string? RevertBlockedReason { get; set; }
    }
}
