namespace Diplomna.Core.DTOs.AutoBuy
{
    public enum AutoBuyRemoveOutcome
    {
        /// <summary>
        /// The setting is gone.
        /// </summary>
        Removed = 0,

        /// <summary>
        /// A member's own setting: the owners and admins were asked to remove it.
        /// </summary>
        RemovalRequested = 1,

        /// <summary>
        /// A member withdrew their own request to add the setting.
        /// </summary>
        RequestWithdrawn = 2
    }

    public class AutoBuyRemoveResultDto
    {
        public AutoBuyRemoveOutcome Outcome { get; set; }
    }
}
