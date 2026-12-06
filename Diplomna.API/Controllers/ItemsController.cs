using Diplomna.API.Extensions;
using Diplomna.Core.DTOs.Items;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    [ApiController]
    [Route("api/labs/{labId:int}/items")]
    [Authorize]
    public class ItemsController : ControllerBase
    {
        private readonly IItemService itemService;

        public ItemsController(IItemService itemService)
        {
            this.itemService = itemService;
        }

        // POST api/labs/5/items  -> add straight to a sector
        [HttpPost]
        public async Task<ActionResult<AddItemResultDto>> Add(int labId, NewItemDto dto)
        {
            var result = await this.itemService.AddAsync(labId, this.User.GetUserId(), dto);
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // GET api/labs/5/items/12  -> item with all its units
        [HttpGet("{itemId:int}")]
        public async Task<ActionResult<ItemDetailsDto>> GetDetails(int labId, int itemId)
        {
            var result = await this.itemService.GetDetailsAsync(labId, itemId, this.User.GetUserId());
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // PUT api/labs/5/items/12/units/40/condition
        [HttpPut("{itemId:int}/units/{unitId:int}/condition")]
        public async Task<ActionResult> ChangeCondition(int labId, int itemId, int unitId, ChangeConditionDto dto)
        {
            var result = await this.itemService.ChangeUnitConditionAsync(
                labId, itemId, unitId, dto.Condition!.Value, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }

        // DELETE api/labs/5/items/12/units/40  -> { itemRemoved: true } when it was the last piece
        [HttpDelete("{itemId:int}/units/{unitId:int}")]
        public async Task<ActionResult> DeleteUnit(int labId, int itemId, int unitId)
        {
            var result = await this.itemService.DeleteUnitAsync(labId, itemId, unitId, this.User.GetUserId());
            return result.Succeeded ? this.Ok(new { itemRemoved = result.Value }) : result.ToErrorResult(this);
        }
    }
}
