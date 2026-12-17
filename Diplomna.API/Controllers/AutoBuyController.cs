using Diplomna.API.Extensions;
using Diplomna.Core.DTOs.AutoBuy;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    /// <summary>
    /// The lab's autobuy settings (the panel under the to-buy list) and their calendar.
    /// </summary>
    [ApiController]
    [Route("api/labs/{labId:int}/autobuy")]
    [Authorize]
    public class AutoBuyController : ControllerBase
    {
        private readonly IAutoBuyService autoBuyService;

        public AutoBuyController(IAutoBuyService autoBuyService)
        {
            this.autoBuyService = autoBuyService;
        }

        // GET api/labs/5/autobuy
        [HttpGet]
        public async Task<ActionResult<List<AutoBuySettingDto>>> Get(int labId)
        {
            var result = await this.autoBuyService.GetAsync(labId, this.User.GetUserId());
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // GET api/labs/5/autobuy/calendar?from=2026-11-30T22:00:00Z&to=2027-01-10T22:00:00Z
        [HttpGet("calendar")]
        public async Task<ActionResult<List<AutoBuyRunDto>>> GetCalendar(int labId, [FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            var result = await this.autoBuyService.GetCalendarAsync(labId, this.User.GetUserId(), from, to);
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // GET api/labs/5/autobuy/sectors/3/items  -> the sector's items with their pieces, for the form
        [HttpGet("sectors/{sectorId:int}/items")]
        public async Task<ActionResult<List<AutoBuyItemOptionDto>>> GetItemOptions(int labId, int sectorId)
        {
            var result = await this.autoBuyService.GetItemOptionsAsync(labId, sectorId, this.User.GetUserId());
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // POST api/labs/5/autobuy  -> active right away for owners/admins, a request for members
        [HttpPost]
        public async Task<ActionResult<AutoBuySettingDto>> Create(int labId, CreateAutoBuyDto dto)
        {
            var result = await this.autoBuyService.CreateAsync(labId, this.User.GetUserId(), dto);
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // DELETE api/labs/5/autobuy/8  -> { outcome: "Removed" | "RemovalRequested" | "RequestWithdrawn" }
        [HttpDelete("{settingId:int}")]
        public async Task<ActionResult<AutoBuyRemoveResultDto>> Remove(int labId, int settingId)
        {
            var result = await this.autoBuyService.RemoveAsync(labId, settingId, this.User.GetUserId());
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }
    }
}
