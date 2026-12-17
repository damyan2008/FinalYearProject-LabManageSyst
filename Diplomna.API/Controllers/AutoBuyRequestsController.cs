using Diplomna.API.Extensions;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    /// <summary>
    /// Owners and admins answering a member's request to add or remove an autobuy setting.
    /// </summary>
    [ApiController]
    [Route("api/autobuy-requests")]
    [Authorize]
    public class AutoBuyRequestsController : ControllerBase
    {
        private readonly IAutoBuyService autoBuyService;

        public AutoBuyRequestsController(IAutoBuyService autoBuyService)
        {
            this.autoBuyService = autoBuyService;
        }

        // POST api/autobuy-requests/4/approve
        [HttpPost("{id:int}/approve")]
        public async Task<ActionResult> Approve(int id)
        {
            var result = await this.autoBuyService.ApproveRequestAsync(id, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }

        // POST api/autobuy-requests/4/reject
        [HttpPost("{id:int}/reject")]
        public async Task<ActionResult> Reject(int id)
        {
            var result = await this.autoBuyService.RejectRequestAsync(id, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }
    }
}
