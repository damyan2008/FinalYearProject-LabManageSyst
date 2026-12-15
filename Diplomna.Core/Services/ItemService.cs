using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Items;
using Diplomna.Data;
using Diplomna.Data.Models;
using Diplomna.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    public class ItemService : IItemService
    {
        private const string SectorNotFound = "Sector not found.";
        private const string ItemNotFound = "Item not found.";

        private readonly ApplicationDbContext dbContext;

        public ItemService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult<List<ItemCardDto>>> GetSectorItemsAsync(int labId, int sectorId, string userId)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<List<ItemCardDto>>.NotFound(LabQueries.LabNotFound);
            }

            if (!await this.SectorExistsAsync(labId, sectorId))
            {
                return ServiceResult<List<ItemCardDto>>.NotFound(SectorNotFound);
            }

            var items = await this.dbContext.Items
                .AsNoTracking()
                .Where(i => i.SectorId == sectorId)
                .OrderBy(i => i.Name)
                .Select(i => new
                {
                    i.Id,
                    i.Name,
                    i.Description,
                    i.ImageUrl,
                    i.Price,
                    Conditions = i.Units.Select(u => u.Condition).ToList()
                })
                .ToListAsync();

            var cards = items
                .Select(i => FillCard(new ItemCardDto(), i.Id, i.Name, i.Description, i.ImageUrl, i.Price, i.Conditions))
                .ToList();

            return ServiceResult<List<ItemCardDto>>.Success(cards);
        }

        public async Task<ServiceResult<ItemDetailsDto>> GetDetailsAsync(int labId, int itemId, string userId)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<ItemDetailsDto>.NotFound(LabQueries.LabNotFound);
            }

            var item = await this.dbContext.Items
                .AsNoTracking()
                .Where(i => i.Id == itemId && i.LabId == labId && !i.Sector.IsDeleted)
                .Select(i => new
                {
                    i.Id,
                    i.Name,
                    i.Description,
                    i.ImageUrl,
                    i.Price,
                    i.SectorId,
                    SectorName = i.Sector.Name,
                    i.CreatedOn,
                    Units = i.Units
                        .OrderBy(u => u.CreatedOn)
                        .ThenBy(u => u.Id)
                        .Select(u => new { u.Id, u.Condition, u.CreatedOn })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (item == null)
            {
                return ServiceResult<ItemDetailsDto>.NotFound(ItemNotFound);
            }

            var details = FillCard(
                new ItemDetailsDto
                {
                    SectorId = item.SectorId,
                    SectorName = item.SectorName,
                    CreatedOn = item.CreatedOn,
                    Units = item.Units
                        .Select((u, index) => new ItemUnitDto
                        {
                            Id = u.Id,
                            Number = index + 1,
                            Condition = u.Condition,
                            CreatedOn = u.CreatedOn
                        })
                        .ToList()
                },
                item.Id, item.Name, item.Description, item.ImageUrl, item.Price,
                item.Units.Select(u => u.Condition).ToList());

            return ServiceResult<ItemDetailsDto>.Success(details);
        }

        public async Task<ServiceResult<AddItemResultDto>> AddAsync(int labId, string userId, NewItemDto dto)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<AddItemResultDto>.NotFound(LabQueries.LabNotFound);
            }

            var sectorId = dto.SectorId!.Value;

            if (!await this.SectorExistsAsync(labId, sectorId))
            {
                return ServiceResult<AddItemResultDto>.Invalid("Choose a sector.", nameof(NewItemDto.SectorId));
            }

            var inventory = new ItemInventory(this.dbContext);
            var (item, created) = await inventory.FindOrCreateAsync(
                labId,
                sectorId,
                dto.Name,
                ItemInventory.CleanOptional(dto.Description),
                ItemInventory.CleanOptional(dto.Brand),
                dto.ImageUrl,
                dto.Price);

            for (var i = 0; i < dto.Quantity; i++)
            {
                item.Units.Add(new ItemUnit { Condition = ItemCondition.New });
            }

            this.dbContext.ItemLogs.Add(new ItemLog
            {
                Action = created ? ItemLogAction.Added : ItemLogAction.QuantityIncreased,
                QuantityChange = dto.Quantity,
                ItemName = item.Name,
                LabId = labId,
                Item = item,
                UserId = userId
            });

            await this.dbContext.SaveChangesAsync();

            return ServiceResult<AddItemResultDto>.Success(new AddItemResultDto
            {
                ItemId = item.Id,
                ItemName = item.Name,
                AddedUnits = dto.Quantity,
                Merged = !created
            });
        }

        public async Task<ServiceResult> ChangeUnitConditionAsync(
            int labId, int itemId, int unitId, ItemCondition condition, string userId)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult.NotFound(LabQueries.LabNotFound);
            }

            var unit = await this.dbContext.ItemUnits
                .Include(u => u.Item)
                .FirstOrDefaultAsync(u => u.Id == unitId
                    && u.ItemId == itemId
                    && u.Item.LabId == labId
                    && !u.Item.Sector.IsDeleted);

            if (unit == null)
            {
                return ServiceResult.NotFound(ItemNotFound);
            }

            if (unit.Condition == condition)
            {
                return ServiceResult.Success();
            }

            var wasUsable = ItemConditions.IsUsable(unit.Condition);
            var isUsable = ItemConditions.IsUsable(condition);

            unit.Condition = condition;
            unit.ConditionChangedOn = DateTime.UtcNow;

            // The quantity only changes when a unit becomes (un)usable: log that.
            if (wasUsable != isUsable)
            {
                this.dbContext.ItemLogs.Add(new ItemLog
                {
                    Action = isUsable ? ItemLogAction.QuantityIncreased : ItemLogAction.QuantityDecreased,
                    QuantityChange = isUsable ? 1 : -1,
                    ItemName = unit.Item.Name,
                    LabId = labId,
                    ItemId = itemId,
                    UserId = userId
                });
            }

            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult<bool>> DeleteUnitAsync(int labId, int itemId, int unitId, string userId)
        {
            var role = await this.dbContext.GetLabRoleAsync(labId, userId);

            if (role == null)
            {
                return ServiceResult<bool>.NotFound(LabQueries.LabNotFound);
            }

            var isRestricted = await this.dbContext.Labs
                .Where(l => l.Id == labId)
                .Select(l => l.IsRestricted)
                .FirstAsync();

            if (!LabPermissions.CanDeleteItems(role.Value, isRestricted))
            {
                return ServiceResult<bool>.Forbidden("In a restricted lab only owners and admins can delete items.");
            }

            var unit = await this.dbContext.ItemUnits
                .Include(u => u.Item)
                .FirstOrDefaultAsync(u => u.Id == unitId
                    && u.ItemId == itemId
                    && u.Item.LabId == labId
                    && !u.Item.Sector.IsDeleted);

            if (unit == null)
            {
                return ServiceResult<bool>.NotFound(ItemNotFound);
            }

            var now = DateTime.UtcNow;
            unit.IsDeleted = true;
            unit.DeletedOn = now;

            // Was this the item's last piece? Then the item goes too (also a soft delete).
            var itemRemoved = !await this.dbContext.ItemUnits
                .AnyAsync(u => u.ItemId == itemId && u.Id != unitId);

            if (itemRemoved)
            {
                unit.Item.IsDeleted = true;
                unit.Item.ModifiedOn = now;
            }

            this.dbContext.ItemLogs.Add(new ItemLog
            {
                Action = itemRemoved ? ItemLogAction.Removed : ItemLogAction.QuantityDecreased,
                // Broken / Unusable pieces were not counted, so the quantity doesn't change for them.
                QuantityChange = ItemConditions.IsUsable(unit.Condition) ? -1 : 0,
                ItemName = unit.Item.Name,
                LabId = labId,
                ItemId = itemId,
                UserId = userId
            });

            await this.dbContext.SaveChangesAsync();

            return ServiceResult<bool>.Success(itemRemoved);
        }

        private Task<bool> SectorExistsAsync(int labId, int sectorId)
            => this.dbContext.Sectors.AnyAsync(s => s.Id == sectorId && s.LabId == labId && !s.IsDeleted);

        private static T FillCard<T>(
            T card, int id, string name, string? description, string? imageUrl, decimal price,
            IReadOnlyCollection<ItemCondition> conditions)
            where T : ItemCardDto
        {
            card.Id = id;
            card.Name = name;
            card.Description = description;
            card.ImageUrl = imageUrl;
            card.Price = price;
            card.TotalUnits = conditions.Count;
            card.Quantity = conditions.Count(ItemConditions.IsUsable);
            card.Conditions = conditions
                .GroupBy(c => c)
                .OrderBy(g => g.Key)
                .Select(g => new ConditionCountDto { Condition = g.Key, Count = g.Count() })
                .ToList();

            return card;
        }
    }
}
