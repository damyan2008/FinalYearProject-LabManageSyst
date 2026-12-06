using Diplomna.Core.Common;

namespace Diplomna.Core.Services
{
    public interface IImageStorageService
    {
        /// <summary>
        /// Checks that the stream really is a JPEG/PNG/WebP/GIF image under the size limit, saves it
        /// under a random name and returns its public URL ("/uploads/{name}").
        /// </summary>
        Task<ServiceResult<string>> SaveImageAsync(Stream content, long length);
    }
}
