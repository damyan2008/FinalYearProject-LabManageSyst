using Diplomna.API.Extensions;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PurchasesController : ControllerBase
    {
        private readonly IPurchaseService purchaseService;

        public PurchasesController(IPurchaseService purchaseService)
        {
            this.purchaseService = purchaseService;
        }

        // POST api/purchases/4/revert
        [HttpPost("{id:int}/revert")]
        public async Task<ActionResult> Revert(int id)
        {
            var result = await this.purchaseService.RevertAsync(id, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }
    }
}
