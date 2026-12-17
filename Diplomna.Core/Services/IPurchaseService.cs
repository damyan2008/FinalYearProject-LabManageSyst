using Diplomna.Core.Common;

namespace Diplomna.Core.Services
{
    public interface IPurchaseService
    {
        /// <summary>
        /// Undoes a purchase: removes the bought units, hides items the purchase created,
        /// and puts the entries back on the to-buy list. For an autobuy purchase the replaced pieces come back.
        /// </summary>
        Task<ServiceResult> RevertAsync(int purchaseId, string userId);

        /// <summary>
        /// Null if the user can revert the purchase right now, otherwise the reason why not.
        /// </summary>
        Task<string?> GetRevertBlockReasonAsync(int purchaseId, string userId);
    }
}
