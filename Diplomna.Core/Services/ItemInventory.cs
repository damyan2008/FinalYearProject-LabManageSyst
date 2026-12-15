using Diplomna.Data;
using Diplomna.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    /// <summary>
    /// Finds the item a new batch of units belongs to. Used by "Add item" and by "Buy".
    /// An item with the same name in the same sector is reused (merged), otherwise a new item is created.
    /// </summary>
    internal sealed class ItemInventory
    {
        private readonly ApplicationDbContext dbContext;

        // Items created earlier in the same request (not saved yet, so a database query wouldn't find them).
        private readonly Dictionary<(int SectorId, string Name), Item> createdInThisRequest = new();

        public ItemInventory(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<(Item Item, bool Created)> FindOrCreateAsync(
            int labId, int sectorId, string name, string? description, string? brand, string? imageUrl, decimal price)
        {
            name = name.Trim();
            var key = (sectorId, name.ToUpperInvariant());

            if (this.createdInThisRequest.TryGetValue(key, out var pending))
            {
                return (pending, false);
            }

            // SQL Server's default collation compares case-insensitively, so "beaker" matches "Beaker".
            var existing = await this.dbContext.Items
                .FirstOrDefaultAsync(i => i.SectorId == sectorId && i.Name == name);

            if (existing != null)
            {
                // Keep the existing item's details; only fill in what it doesn't have yet.
                existing.Description ??= description;
                existing.Brand ??= brand;
                existing.ImageUrl ??= imageUrl;
                return (existing, false);
            }

            var item = new Item
            {
                LabId = labId,
                SectorId = sectorId,
                Name = name,
                Description = description,
                Brand = brand,
                ImageUrl = imageUrl,
                Price = price
            };

            this.dbContext.Items.Add(item);
            this.createdInThisRequest[key] = item;

            return (item, true);
        }

        public static string? CleanOptional(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
