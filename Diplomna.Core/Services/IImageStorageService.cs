using Diplomna.Core.Common;

namespace Diplomna.Core.Services
{
    /// <summary>
    /// A saved image: its public URL ("/uploads/{name}") and whether this save wrote a new file
    /// (false when the very same image was already stored and is reused).
    /// </summary>
    public sealed record StoredImage(string Url, bool IsNew);

    public interface IImageStorageService
    {
        /// <summary>
        /// Checks that the stream really is a JPEG/PNG/WebP/GIF image under the size limit and saves it.
        /// The file is named after its content, so the same image uploaded twice is stored only once.
        /// </summary>
        Task<ServiceResult<StoredImage>> SaveImageAsync(Stream content, long length);

        /// <summary>
        /// Downloads an image from a public http(s) address and saves it like an upload.
        /// Addresses inside the server's own network (localhost, 10.x, 192.168.x, ...) are refused.
        /// </summary>
        Task<ServiceResult<StoredImage>> DownloadImageAsync(Uri url, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a stored image by its public URL. Only for images nothing points to yet
        /// (e.g. ones a failed import had just downloaded). Unknown URLs are ignored.
        /// </summary>
        void DeleteImage(string url);
    }
}
