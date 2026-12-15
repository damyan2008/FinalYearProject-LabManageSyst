using Diplomna.API.Extensions;
using Diplomna.Core.DTOs.Items;
using Diplomna.Core.DTOs.ShoppingList;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.API.Controllers
{
    /// <summary>
    /// The lab's "To buy" list.
    /// </summary>
    [ApiController]
    [Route("api/labs/{labId:int}/to-buy")]
    [Authorize]
    public class ShoppingListController : ControllerBase
    {
        private readonly IShoppingListService shoppingListService;

        public ShoppingListController(IShoppingListService shoppingListService)
        {
            this.shoppingListService = shoppingListService;
        }

        // GET api/labs/5/to-buy
        [HttpGet]
        public async Task<ActionResult<List<ShoppingListEntryDto>>> Get(int labId)
        {
            var result = await this.shoppingListService.GetAsync(labId, this.User.GetUserId());
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // POST api/labs/5/to-buy
        [HttpPost]
        public async Task<ActionResult<ShoppingListEntryDto>> Add(int labId, NewItemDto dto)
        {
            var result = await this.shoppingListService.AddAsync(labId, this.User.GetUserId(), dto);
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // POST api/labs/5/to-buy/import  (multipart/form-data: sectorId, file)
        // A spreadsheet with the columns Name, Price, Description, Brand, ImgURL -> entries in that sector.
        [HttpPost("import")]
        [RequestSizeLimit(SpreadsheetMaxBytes + 64 * 1024)]
        public async Task<ActionResult<ImportResultDto>> Import(
            int labId, [FromForm] int? sectorId, IFormFile? file, CancellationToken cancellationToken)
        {
            if (file == null)
            {
                this.ModelState.AddModelError("file", "Choose a spreadsheet file.");
                return this.ValidationProblem(this.ModelState);
            }

            await using var stream = file.OpenReadStream();
            var result = await this.shoppingListService.ImportAsync(
                labId, this.User.GetUserId(), sectorId, stream, file.FileName, file.Length, cancellationToken);

            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // DELETE api/labs/5/to-buy/9  -> take it off the list without buying
        [HttpDelete("{entryId:int}")]
        public async Task<ActionResult> Remove(int labId, int entryId)
        {
            var result = await this.shoppingListService.RemoveAsync(labId, entryId, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }

        // POST api/labs/5/to-buy/buy  { entryIds: [9, 10] }
        [HttpPost("buy")]
        public async Task<ActionResult<PurchaseResultDto>> Buy(int labId, BuyDto dto)
        {
            var result = await this.shoppingListService.BuyAsync(labId, this.User.GetUserId(), dto.EntryIds);
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }
    }
}
