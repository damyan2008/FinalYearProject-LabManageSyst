using Diplomna.Core.Common;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.Services
{
    /// <summary>
    /// Stores uploaded item images as files in one folder. The API serves that folder at /uploads.
    /// </summary>
    public class ImageStorageService : IImageStorageService
    {
        public const string PublicPath = "/uploads";

        private const string FileField = "file";

        private readonly string rootPath;

        public ImageStorageService(string rootPath)
        {
            this.rootPath = rootPath;
            Directory.CreateDirectory(rootPath);
        }

        public async Task<ServiceResult<string>> SaveImageAsync(Stream content, long length)
        {
            if (length <= 0)
            {
                return ServiceResult<string>.Invalid("Choose an image to upload.", FileField);
            }

            if (length > ImageMaxBytes)
            {
                return ServiceResult<string>.Invalid(
                    $"The image is too large (max {ImageMaxBytes / (1024 * 1024)} MB).", FileField);
            }

            // Read the start of the file to see what it really is; the file name and the
            // content type sent by the browser can't be trusted.
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer);
            var bytes = buffer.ToArray();

            var extension = DetectImageExtension(bytes);

            if (extension == null)
            {
                return ServiceResult<string>.Invalid("Only JPG, PNG, WebP and GIF images are allowed.", FileField);
            }

            var fileName = $"{Guid.NewGuid():N}.{extension}";
            await File.WriteAllBytesAsync(Path.Combine(this.rootPath, fileName), bytes);

            return ServiceResult<string>.Success($"{PublicPath}/{fileName}");
        }

        private static string? DetectImageExtension(byte[] bytes)
        {
            static bool StartsWith(byte[] data, params byte[] signature)
                => data.Length >= signature.Length && data.AsSpan(0, signature.Length).SequenceEqual(signature);

            if (StartsWith(bytes, 0xFF, 0xD8, 0xFF))
            {
                return "jpg";
            }

            if (StartsWith(bytes, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A))
            {
                return "png";
            }

            if (StartsWith(bytes, (byte)'G', (byte)'I', (byte)'F', (byte)'8'))
            {
                return "gif";
            }

            // RIFF....WEBP
            if (bytes.Length >= 12
                && StartsWith(bytes, (byte)'R', (byte)'I', (byte)'F', (byte)'F')
                && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            {
                return "webp";
            }

            return null;
        }
    }
}
