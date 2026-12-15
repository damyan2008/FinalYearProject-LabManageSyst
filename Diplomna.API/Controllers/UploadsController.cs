using Diplomna.API.Extensions;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UploadsController : ControllerBase
    {
        private readonly IImageStorageService imageStorage;

        public UploadsController(IImageStorageService imageStorage)
        {
            this.imageStorage = imageStorage;
        }

        // POST api/uploads/images  (multipart/form-data, field "file")  -> { url: "/uploads/....jpg" }
        [HttpPost("images")]
        [RequestSizeLimit(ImageMaxBytes + 64 * 1024)]
        public async Task<ActionResult> UploadImage(IFormFile? file)
        {
            if (file == null)
            {
                this.ModelState.AddModelError("file", "Choose an image to upload.");
                return this.ValidationProblem(this.ModelState);
            }

            await using var stream = file.OpenReadStream();
            var result = await this.imageStorage.SaveImageAsync(stream, file.Length);

            return result.Succeeded ? this.Ok(new { url = result.Value!.Url }) : result.ToErrorResult(this);
        }
    }
}
