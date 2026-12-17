namespace Diplomna.Data.Models.Enums
{
    public enum AutoBuySettingStatus
    {
        /// <summary>
        /// Made by a regular member, waiting for an owner or admin to approve it. Does not run yet.
        /// </summary>
        Pending = 0,

        /// <summary>
        /// Runs on its schedule.
        /// </summary>
        Active = 1,

        /// <summary>
        /// An owner or admin rejected the request to add it.
        /// </summary>
        Rejected = 2,

        /// <summary>
        /// Was active and has been removed.
        /// </summary>
        Removed = 3,

        /// <summary>
        /// The member who asked for it withdrew the request before anyone answered.
        /// </summary>
        Cancelled = 4
    }
}
