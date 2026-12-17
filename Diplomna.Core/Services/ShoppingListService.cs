using System.Collections.Concurrent;
using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Items;
using Diplomna.Core.DTOs.ShoppingList;
using Diplomna.Data;
using Diplomna.Data.Models;
using Diplomna.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.Services
{
    public class ShoppingListService : IShoppingListService
    {
        // Images are downloaded a few at a time, and the whole import gets a time budget for them.
        private const int ParallelImageDownloads = 4;
        private static readonly TimeSpan ImageDownloadBudget = TimeSpan.FromSeconds(90);

        private readonly ApplicationDbContext dbContext;
        private readonly IImageStorageService imageStorage;

        public ShoppingListService(ApplicationDbContext dbContext, IImageStorageService imageStorage)
        {
            this.dbContext = dbContext;
            this.imageStorage = imageStorage;
        }

        public async Task<ServiceResult<List<ShoppingListEntryDto>>> GetAsync(int labId, string userId)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<List<ShoppingListEntryDto>>.NotFound(LabQueries.LabNotFound);
            }

            var entries = await this.OpenEntries(labId)
                .AsNoTracking()
                .OrderByDescending(e => e.AddedOn)
                .ThenBy(e => e.Id) // an imported file keeps its row order
                .Select(e => new ShoppingListEntryDto
                {
                    Id = e.Id,
                    Name = e.Name,
                    Description = e.Description,
                    Brand = e.Brand,
                    ImageUrl = e.ImageUrl,
                    Quantity = e.Quantity,
                    UnitPrice = e.UnitPrice,
                    TotalPrice = e.UnitPrice * e.Quantity,
                    SectorId = e.SectorId,
                    SectorName = e.Sector.Name,
                    AddedByUserName = e.AddedBy.UserName!,
                    AddedOn = e.AddedOn
                })
                .ToListAsync();

            return ServiceResult<List<ShoppingListEntryDto>>.Success(entries);
        }

        public async Task<ServiceResult<ShoppingListEntryDto>> AddAsync(int labId, string userId, NewItemDto dto)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<ShoppingListEntryDto>.NotFound(LabQueries.LabNotFound);
            }

            var sector = await this.dbContext.Sectors
                .FirstOrDefaultAsync(s => s.Id == dto.SectorId && s.LabId == labId && !s.IsDeleted);

            if (sector == null)
            {
                return ServiceResult<ShoppingListEntryDto>.Invalid("Choose a sector.", nameof(NewItemDto.SectorId));
            }

            var entry = new ShoppingListItem
            {
                LabId = labId,
                SectorId = sector.Id,
                Name = dto.Name.Trim(),
                Description = ItemInventory.CleanOptional(dto.Description),
                Brand = ItemInventory.CleanOptional(dto.Brand),
                ImageUrl = dto.ImageUrl,
                Quantity = dto.Quantity,
                UnitPrice = dto.Price,
                AddedById = userId
            };

            this.dbContext.ShoppingListItems.Add(entry);
            await this.dbContext.SaveChangesAsync();

            var userName = await this.dbContext.Users
                .Where(u => u.Id == userId)
                .Select(u => u.UserName!)
                .FirstAsync();

            return ServiceResult<ShoppingListEntryDto>.Success(new ShoppingListEntryDto
            {
                Id = entry.Id,
                Name = entry.Name,
                Description = entry.Description,
                Brand = entry.Brand,
                ImageUrl = entry.ImageUrl,
                Quantity = entry.Quantity,
                UnitPrice = entry.UnitPrice,
                TotalPrice = entry.TotalPrice,
                SectorId = sector.Id,
                SectorName = sector.Name,
                AddedByUserName = userName,
                AddedOn = entry.AddedOn
            });
        }

        public async Task<ServiceResult<ImportResultDto>> ImportAsync(
            int labId,
            string userId,
            int? sectorId,
            Stream content,
            string fileName,
            long length,
            CancellationToken cancellationToken = default)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<ImportResultDto>.NotFound(LabQueries.LabNotFound);
            }

            var sector = await this.dbContext.Sectors
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == sectorId && s.LabId == labId && !s.IsDeleted, cancellationToken);

            if (sector == null)
            {
                return ServiceResult<ImportResultDto>.Invalid("Choose a sector first.", "sectorId");
            }

            if (length <= 0)
            {
                return ServiceResult<ImportResultDto>.Invalid("The file is empty.", "file");
            }

            if (length > SpreadsheetMaxBytes)
            {
                return ServiceResult<ImportResultDto>.Invalid(
                    $"The file is too large (max {SpreadsheetMaxBytes / (1024 * 1024)} MB).", "file");
            }

            if (!SpreadsheetReader.IsSupported(fileName))
            {
                return ServiceResult<ImportResultDto>.Invalid("Use a .csv, .xlsx, .xls or .ods file.", "file");
            }

            // The readers need to jump around in the file; uploads arrive as a forward-only stream.
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, cancellationToken);
            buffer.Position = 0;

            // Header + the allowed rows + one more, so "too many rows" can be told apart from "exactly the limit".
            var read = SpreadsheetReader.Read(buffer, fileName, SpreadsheetMaxRows + 2);

            if (!read.Succeeded)
            {
                return ServiceResult<ImportResultDto>.Invalid(read.Error!, read.Field);
            }

            var sheet = read.Value!;
            var result = new ImportResultDto { SectorName = sector.Name };
            var parsed = ToBuyImportRows.Parse(sheet.Rows, result.SkippedRows, result.Warnings, result.Notices);

            if (!parsed.Succeeded)
            {
                return ServiceResult<ImportResultDto>.Invalid(parsed.Error!, parsed.Field);
            }

            if (sheet.OtherSheetsWithData.Count > 0)
            {
                var names = string.Join(", ", sheet.OtherSheetsWithData.Select(n => $"\"{n}\""));
                var word = sheet.OtherSheetsWithData.Count == 1 ? "sheet was" : "sheets were";
                result.Notices.Add($"Only the first sheet was read. {sheet.OtherSheetsWithData.Count} more {word} " +
                    $"not read: {names}. Put each list in its own file, or move it to the first sheet.");
            }

            var rows = parsed.Value!;
            var images = await this.DownloadImagesAsync(rows, result.Warnings, cancellationToken);

            // One timestamp for the whole file, so the list shows it in the file's order (see GetAsync).
            var importedOn = DateTime.UtcNow;

            foreach (var row in rows)
            {
                this.dbContext.ShoppingListItems.Add(new ShoppingListItem
                {
                    LabId = labId,
                    SectorId = sector.Id,
                    Name = row.Name,
                    Description = row.Description,
                    Brand = row.Brand,
                    ImageUrl = row.ImageUrl != null ? images.GetValueOrDefault(row.ImageUrl)?.Url : null,
                    Quantity = row.Quantity,
                    UnitPrice = row.Price,
                    AddedById = userId,
                    AddedOn = importedOn
                });
            }

            try
            {
                await this.dbContext.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Nothing was added, so the pictures downloaded just for these rows would be left unused.
                // Images that were already stored before (IsNew = false) stay: other items may use them.
                this.DeleteNewImages(images.Values);
                throw;
            }

            result.AddedCount = rows.Count;
            result.SkippedRows.Sort((a, b) => a.Row.CompareTo(b.Row));
            result.Warnings.Sort((a, b) => a.Row.CompareTo(b.Row));

            return ServiceResult<ImportResultDto>.Success(result);
        }

        /// <summary>
        /// Downloads every distinct image link once. Returns link -> stored image for the ones that worked;
        /// the rest become warnings (the row is still added, without a picture).
        /// </summary>
        private async Task<Dictionary<Uri, StoredImage>> DownloadImagesAsync(
            List<ImportedRow> rows, List<ImportRowIssueDto> warnings, CancellationToken cancellationToken)
        {
            var links = rows.Where(r => r.ImageUrl != null).Select(r => r.ImageUrl!).Distinct().ToList();
            var saved = new ConcurrentDictionary<Uri, StoredImage>();
            var failed = new ConcurrentDictionary<Uri, string>();

            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(ImageDownloadBudget);

            try
            {
                await Parallel.ForEachAsync(
                    links,
                    new ParallelOptions { MaxDegreeOfParallelism = ParallelImageDownloads, CancellationToken = budget.Token },
                    async (link, token) =>
                    {
                        var download = await this.imageStorage.DownloadImageAsync(link, token);

                        if (download.Succeeded)
                        {
                            saved[link] = download.Value!;
                        }
                        else
                        {
                            failed[link] = download.Error!;
                        }
                    });
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Out of time: whatever is not downloaded yet is reported below.
            }
            catch (OperationCanceledException)
            {
                // The user left or the request was aborted: nothing will be added.
                this.DeleteNewImages(saved.Values);
                throw;
            }

            foreach (var row in rows.Where(r => r.ImageUrl != null && !saved.ContainsKey(r.ImageUrl)))
            {
                var reason = failed.GetValueOrDefault(row.ImageUrl!) ?? "downloading the images took too long.";
                warnings.Add(new ImportRowIssueDto { Row = row.Row, Message = $"added without an image: {reason}" });
            }

            return new Dictionary<Uri, StoredImage>(saved);
        }

        private void DeleteNewImages(IEnumerable<StoredImage> images)
        {
            foreach (var image in images.Where(i => i.IsNew).DistinctBy(i => i.Url))
            {
                this.imageStorage.DeleteImage(image.Url);
            }
        }

        public async Task<ServiceResult> RemoveAsync(int labId, int entryId, string userId)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult.NotFound(LabQueries.LabNotFound);
            }

            var entry = await this.OpenEntries(labId).FirstOrDefaultAsync(e => e.Id == entryId);

            if (entry == null)
            {
                return ServiceResult.NotFound("This item is no longer on the to-buy list.");
            }

            entry.IsRemoved = true;
            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult<PurchaseResultDto>> BuyAsync(int labId, string userId, IReadOnlyCollection<int> entryIds)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<PurchaseResultDto>.NotFound(LabQueries.LabNotFound);
            }

            var ids = entryIds.Distinct().ToList();

            var entries = await this.OpenEntries(labId)
                .Where(e => ids.Contains(e.Id))
                .OrderBy(e => e.AddedOn)
                .ToListAsync();

            if (entries.Count == 0 || entries.Count != ids.Count)
            {
                return ServiceResult<PurchaseResultDto>.Invalid(
                    "Some of the selected items are no longer on the to-buy list. Refresh and try again.");
            }

            var purchase = new Purchase
            {
                LabId = labId,
                BoughtById = userId
            };

            var inventory = new ItemInventory(this.dbContext);

            foreach (var entry in entries)
            {
                var (item, created) = await inventory.FindOrCreateAsync(
                    labId, entry.SectorId, entry.Name, entry.Description, entry.Brand, entry.ImageUrl, entry.UnitPrice);

                var line = new PurchaseLine
                {
                    ItemName = item.Name,
                    Quantity = entry.Quantity,
                    UnitPrice = entry.UnitPrice,
                    CreatedItem = created,
                    ShoppingListItem = entry,
                    Item = item
                };

                for (var i = 0; i < entry.Quantity; i++)
                {
                    var unit = new ItemUnit { Condition = ItemCondition.New, PurchaseLine = line };
                    item.Units.Add(unit);
                    line.Units.Add(unit);
                }

                purchase.Lines.Add(line);
                entry.IsPurchased = true;

                this.dbContext.ItemLogs.Add(new ItemLog
                {
                    Action = ItemLogAction.Bought,
                    QuantityChange = entry.Quantity,
                    ItemName = item.Name,
                    LabId = labId,
                    Item = item,
                    UserId = userId
                });
            }

            this.dbContext.Purchases.Add(purchase);
            await this.AddPurchaseNotificationsAsync(labId, userId, purchase, entries);

            await this.dbContext.SaveChangesAsync();

            return ServiceResult<PurchaseResultDto>.Success(new PurchaseResultDto
            {
                PurchaseId = purchase.Id,
                EntryCount = entries.Count,
                UnitCount = entries.Sum(e => e.Quantity),
                TotalPrice = entries.Sum(e => e.TotalPrice)
            });
        }

        /// <summary>
        /// "You bought ..." for the buyer, "{user} bought ..." for every owner and admin.
        /// </summary>
        private async Task AddPurchaseNotificationsAsync(
            int labId, string buyerId, Purchase purchase, List<ShoppingListItem> entries)
        {
            var labName = await this.dbContext.Labs.Where(l => l.Id == labId).Select(l => l.Name).FirstAsync();
            var buyerName = await this.dbContext.Users.Where(u => u.Id == buyerId).Select(u => u.UserName!).FirstAsync();

            var itemWord = entries.Count == 1 ? "item" : "items";
            var summary = NotificationText.Summary(entries.Select(e => (e.Name, e.Quantity)));
            var details = $"bought {entries.Count} {itemWord} in {labName}: {summary}.";

            var recipients = (await this.dbContext.GetLabManagerIdsAsync(labId))
                .Append(buyerId)
                .Distinct();

            foreach (var recipientId in recipients)
            {
                var message = recipientId == buyerId ? $"You {details}" : $"{buyerName} {details}";

                this.dbContext.Notifications.Add(new Notification
                {
                    UserId = recipientId,
                    Type = NotificationType.Purchase,
                    LabId = labId,
                    Message = NotificationText.Fit(message),
                    Purchase = purchase
                });
            }
        }

        /// <summary>
        /// Entries still waiting to be bought, in sectors that still exist.
        /// </summary>
        private IQueryable<ShoppingListItem> OpenEntries(int labId)
            => this.dbContext.ShoppingListItems
                .Where(e => e.LabId == labId && !e.IsPurchased && !e.IsRemoved && !e.Sector.IsDeleted);
    }
}
