using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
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

        private static readonly TimeSpan DownloadTimeout = TimeSpan.FromSeconds(15);

        // One client for the whole app (the service is a singleton).
        private static readonly HttpClient Downloader = CreateDownloader();

        private readonly string rootPath;

        public ImageStorageService(string rootPath)
        {
            this.rootPath = rootPath;
            Directory.CreateDirectory(rootPath);
        }

        public async Task<ServiceResult<StoredImage>> DownloadImageAsync(Uri url, CancellationToken cancellationToken = default)
        {
            if (!url.IsAbsoluteUri || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
            {
                return ServiceResult<StoredImage>.Invalid("the image link must start with http:// or https://.", FileField);
            }

            try
            {
                using var response = await Downloader.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return ServiceResult<StoredImage>.Invalid(
                        $"the image link answered {(int)response.StatusCode} ({response.ReasonPhrase}).", FileField);
                }

                if (response.Content.Headers.ContentLength > ImageMaxBytes)
                {
                    return TooLarge();
                }

                // Read one byte past the limit, so a server that lies about (or omits) the length is still caught.
                await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var buffer = new MemoryStream();
                var chunk = new byte[81920];
                int read;

                while ((read = await body.ReadAsync(chunk, cancellationToken)) > 0)
                {
                    buffer.Write(chunk, 0, read);

                    if (buffer.Length > ImageMaxBytes)
                    {
                        return TooLarge();
                    }
                }

                if (buffer.Length == 0)
                {
                    return ServiceResult<StoredImage>.Invalid("the image link returned an empty file.", FileField);
                }

                buffer.Position = 0;
                var saved = await this.SaveImageAsync(buffer, buffer.Length);

                // Size is already checked, so a failure here means it isn't a real image (e.g. an HTML page).
                return saved.Succeeded
                    ? saved
                    : ServiceResult<StoredImage>.Invalid("the image link is not a JPG, PNG, WebP or GIF image.", FileField);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return ServiceResult<StoredImage>.Invalid("the image link took too long to answer.", FileField);
            }
            catch (HttpRequestException ex) when (ex.InnerException is BlockedAddressException)
            {
                return ServiceResult<StoredImage>.Invalid("the image link points to a private network address.", FileField);
            }
            catch (HttpRequestException)
            {
                return ServiceResult<StoredImage>.Invalid("the image link could not be reached.", FileField);
            }

            static ServiceResult<StoredImage> TooLarge()
                => ServiceResult<StoredImage>.Invalid(
                    $"the image is larger than {ImageMaxBytes / (1024 * 1024)} MB.", FileField);
        }

        public async Task<ServiceResult<StoredImage>> SaveImageAsync(Stream content, long length)
        {
            if (length <= 0)
            {
                return ServiceResult<StoredImage>.Invalid("Choose an image to upload.", FileField);
            }

            if (length > ImageMaxBytes)
            {
                return ServiceResult<StoredImage>.Invalid(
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
                return ServiceResult<StoredImage>.Invalid("Only JPG, PNG, WebP and GIF images are allowed.", FileField);
            }

            // Named after a hash of the bytes: the same picture always gets the same name,
            // so adding it again reuses the stored file instead of taking up space twice.
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes))[..32];
            var fileName = $"{hash}.{extension}";
            var path = Path.Combine(this.rootPath, fileName);
            var url = $"{PublicPath}/{fileName}";

            if (File.Exists(path))
            {
                return ServiceResult<StoredImage>.Success(new StoredImage(url, IsNew: false));
            }

            // Write to a temporary name first and then move it into place, so a half-written file
            // (e.g. the server stopped mid-write) never sits under the final name and gets reused.
            var tempPath = Path.Combine(this.rootPath, $"{Guid.NewGuid():N}.tmp");

            try
            {
                await File.WriteAllBytesAsync(tempPath, bytes);
                File.Move(tempPath, path, overwrite: false);
            }
            catch (IOException) when (File.Exists(path))
            {
                // Another request saved the same image a moment ago; that file is just as good.
                File.Delete(tempPath);
                return ServiceResult<StoredImage>.Success(new StoredImage(url, IsNew: false));
            }

            return ServiceResult<StoredImage>.Success(new StoredImage(url, IsNew: true));
        }

        public void DeleteImage(string url)
        {
            // Only names this service creates; never a path outside the uploads folder.
            if (!Regex.IsMatch(url, UploadedImageUrlPattern))
            {
                return;
            }

            var path = Path.Combine(this.rootPath, url[(PublicPath.Length + 1)..]);

            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // In use or already gone: an unused file left behind is harmless.
            }
        }

        private static HttpClient CreateDownloader()
        {
            var handler = new SocketsHttpHandler
            {
                // A proxy would hide the real address from the check below.
                UseProxy = false,
                AllowAutoRedirect = true,
                MaxAutomaticRedirections = 3,
                AutomaticDecompression = DecompressionMethods.All,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),

                // The address check happens on every connection (redirects included) after the DNS lookup,
                // so a public name that resolves to a private address is refused too.
                ConnectCallback = async (context, cancellationToken) =>
                {
                    var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken);

                    if (addresses.Length == 0 || !addresses.All(IsPublicAddress))
                    {
                        throw new BlockedAddressException();
                    }

                    var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };

                    try
                    {
                        await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
                        return new NetworkStream(socket, ownsSocket: true);
                    }
                    catch
                    {
                        socket.Dispose();
                        throw;
                    }
                }
            };

            var client = new HttpClient(handler) { Timeout = DownloadTimeout };
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("LabManage-ImageImport", "1.0"));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("image/*"));

            return client;
        }

        /// <summary>
        /// False for loopback, private, link-local, carrier-grade NAT, multicast and other non-internet ranges.
        /// </summary>
        private static bool IsPublicAddress(IPAddress address)
        {
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            if (IPAddress.IsLoopback(address))
            {
                return false;
            }

            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                var b = address.GetAddressBytes();

                return !(b[0] == 0
                    || b[0] == 10
                    || b[0] == 127
                    || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
                    || (b[0] == 169 && b[1] == 254)
                    || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                    || (b[0] == 192 && b[1] == 0 && b[2] == 0)
                    || (b[0] == 192 && b[1] == 168)
                    || (b[0] == 198 && (b[1] == 18 || b[1] == 19))
                    || b[0] >= 224);
            }

            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                var first = address.GetAddressBytes()[0];

                return !(address.Equals(IPAddress.IPv6Any)
                    || address.IsIPv6LinkLocal
                    || address.IsIPv6SiteLocal
                    || address.IsIPv6Multicast
                    || (first & 0xFE) == 0xFC); // fc00::/7 unique local
            }

            return false;
        }

        private sealed class BlockedAddressException : Exception
        {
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
