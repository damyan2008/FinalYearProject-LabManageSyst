using Diplomna.API.Extensions;
using Diplomna.Core.DTOs.Items;
using Diplomna.Core.DTOs.Sectors;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    [ApiController]
    [Route("api/labs/{labId:int}/sectors")]
    [Authorize]
    public class SectorsController : ControllerBase
    {
        private readonly ISectorService sectorService;
        private readonly IItemService itemService;

        public SectorsController(ISectorService sectorService, IItemService itemService)
        {
            this.sectorService = sectorService;
            this.itemService = itemService;
        }

        // GET api/labs/5/sectors
        [HttpGet]
        public async Task<ActionResult<List<SectorDto>>> GetAll(int labId)
        {
            var result = await this.sectorService.GetAllAsync(labId, this.User.GetUserId());
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // POST api/labs/5/sectors
        [HttpPost]
        public async Task<ActionResult<SectorDto>> Create(int labId, CreateSectorDto dto)
        {
            var result = await this.sectorService.CreateAsync(labId, this.User.GetUserId(), dto);
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // DELETE api/labs/5/sectors/3  -> soft delete
        [HttpDelete("{sectorId:int}")]
        public async Task<ActionResult> Delete(int labId, int sectorId)
        {
            var result = await this.sectorService.DeleteAsync(labId, sectorId, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }

        // GET api/labs/5/sectors/3/items
        [HttpGet("{sectorId:int}/items")]
        public async Task<ActionResult<List<ItemCardDto>>> GetItems(int labId, int sectorId)
        {
            var result = await this.itemService.GetSectorItemsAsync(labId, sectorId, this.User.GetUserId());
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }
    }
}
