using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Items;
using Diplomna.Core.DTOs.ShoppingList;

namespace Diplomna.Core.Services
{
    public interface IShoppingListService
    {
        /// <summary>
        /// Every open to-buy entry of the lab (all sectors); the frontend filters by sector and name.
        /// </summary>
        Task<ServiceResult<List<ShoppingListEntryDto>>> GetAsync(int labId, string userId);

        Task<ServiceResult<ShoppingListEntryDto>> AddAsync(int labId, string userId, NewItemDto dto);

        /// <summary>
        /// Takes an entry off the list without buying it.
        /// </summary>
        Task<ServiceResult> RemoveAsync(int labId, int entryId, string userId);

        /// <summary>
        /// Moves the entries into their sectors as New units and notifies the buyer and the lab's owners/admins.
        /// </summary>
        Task<ServiceResult<PurchaseResultDto>> BuyAsync(int labId, string userId, IReadOnlyCollection<int> entryIds);
    }
}
