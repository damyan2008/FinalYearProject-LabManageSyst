namespace Diplomna.Data.Models.Enums
{
    public enum NotificationType
    {
        /// <summary>
        /// Plain text notification, nothing to act on.
        /// </summary>
        General = 0,

        /// <summary>
        /// Linked to a <see cref="LabInvitation"/> that can be accepted or declined.
        /// </summary>
        LabInvitation = 1,

        /// <summary>
        /// Linked to a <see cref="Purchase"/> that can be reverted.
        /// </summary>
        Purchase = 2,

        /// <summary>
        /// A <see cref="Purchase"/> was reverted (sent to the buyer and the lab's owners).
        /// </summary>
        PurchaseReverted = 3,

        /// <summary>
        /// Linked to an <see cref="AutoBuyRequest"/> that owners and admins can approve or reject.
        /// </summary>
        AutoBuyRequest = 4,

        /// <summary>
        /// Plain text about an autobuy setting: a request was approved, rejected or withdrawn, or a setting was removed.
        /// </summary>
        AutoBuyUpdate = 5
    }
}
