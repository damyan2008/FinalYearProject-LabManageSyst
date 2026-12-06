using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Sectors;

namespace Diplomna.Core.Services
{
    public interface ISectorService
    {
        Task<ServiceResult<List<SectorDto>>> GetAllAsync(int labId, string userId);

        /// <summary>
        /// Owners and admins only.
        /// </summary>
        Task<ServiceResult<SectorDto>> CreateAsync(int labId, string userId, CreateSectorDto dto);

        /// <summary>
        /// Soft-deletes the sector; its items and to-buy entries are hidden with it. Owners and admins only.
        /// </summary>
        Task<ServiceResult> DeleteAsync(int labId, int sectorId, string userId);
    }
}
