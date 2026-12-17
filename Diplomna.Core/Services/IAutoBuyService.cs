using Diplomna.Core.Common;
using Diplomna.Core.DTOs.AutoBuy;

namespace Diplomna.Core.Services
{
    /// <summary>
    /// Autobuy settings: replace the worn (not New) pieces of chosen items on a weekly or monthly schedule.
    /// Owners and admins add and remove settings directly; members' additions and removals need their approval.
    /// </summary>
    public interface IAutoBuyService
    {
        /// <summary>
        /// Active and pending settings of every sector of the lab (the frontend filters by sector).
        /// </summary>
        Task<ServiceResult<List<AutoBuySettingDto>>> GetAsync(int labId, string userId);

        /// <summary>
        /// Planned runs of every active and pending setting of the lab between the two moments (UTC).
        /// Every member can see them.
        /// </summary>
        Task<ServiceResult<List<AutoBuyRunDto>>> GetCalendarAsync(int labId, string userId, DateTime fromUtc, DateTime toUtc);

        /// <summary>
        /// The sector's items with their pieces, for the "Add autobuy" form.
        /// </summary>
        Task<ServiceResult<List<AutoBuyItemOptionDto>>> GetItemOptionsAsync(int labId, int sectorId, string userId);

        /// <summary>
        /// Active right away for owners and admins; for members it waits for an owner's or admin's approval.
        /// </summary>
        Task<ServiceResult<AutoBuySettingDto>> CreateAsync(int labId, string userId, CreateAutoBuyDto dto);

        /// <summary>
        /// Owners and admins remove any setting. A member asks to remove their own active setting,
        /// or withdraws their own pending one.
        /// </summary>
        Task<ServiceResult<AutoBuyRemoveResultDto>> RemoveAsync(int labId, int settingId, string userId);

        Task<ServiceResult> ApproveRequestAsync(int requestId, string userId);

        Task<ServiceResult> RejectRequestAsync(int requestId, string userId);

        /// <summary>
        /// Active settings whose next run has come.
        /// </summary>
        Task<List<int>> GetDueSettingIdsAsync(DateTime utcNow, CancellationToken cancellationToken = default);

        /// <summary>
        /// Replaces the setting's worn pieces with new ones (one purchase, revertable) and moves its next run on.
        /// </summary>
        Task RunAsync(int settingId, DateTime utcNow, CancellationToken cancellationToken = default);

        /// <summary>
        /// Moves the next run on without running (after a run failed, so it isn't retried every minute).
        /// </summary>
        Task SkipRunAsync(int settingId, DateTime utcNow, CancellationToken cancellationToken = default);
    }
}
