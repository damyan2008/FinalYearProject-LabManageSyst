using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Items;
using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.Services
{
    public interface IItemService
    {
        Task<ServiceResult<List<ItemCardDto>>> GetSectorItemsAsync(int labId, int sectorId, string userId);

        Task<ServiceResult<ItemDetailsDto>> GetDetailsAsync(int labId, int itemId, string userId);

        /// <summary>
        /// Adds units (all New) straight to a sector, merging into an item with the same name if there is one.
        /// </summary>
        Task<ServiceResult<AddItemResultDto>> AddAsync(int labId, string userId, NewItemDto dto);

        Task<ServiceResult> ChangeUnitConditionAsync(int labId, int itemId, int unitId, ItemCondition condition, string userId);

        /// <summary>
        /// Soft-deletes one piece. When it was the last piece, the item itself is removed too (returns true).
        /// </summary>
        Task<ServiceResult<bool>> DeleteUnitAsync(int labId, int itemId, int unitId, string userId);
    }
}
