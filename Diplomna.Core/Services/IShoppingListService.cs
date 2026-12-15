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
        /// Adds every valid row of a spreadsheet (Name, Price, Description, Brand, ImgURL) to the sector's to-buy list.
        /// Image links are downloaded into the uploads folder. Bad rows are skipped and reported.
        /// </summary>
        Task<ServiceResult<ImportResultDto>> ImportAsync(
            int labId,
            string userId,
            int? sectorId,
            Stream content,
            string fileName,
            long length,
            CancellationToken cancellationToken = default);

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
