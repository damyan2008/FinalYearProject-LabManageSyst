using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Sectors;
using Diplomna.Data;
using Diplomna.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    public class SectorService : ISectorService
    {
        private readonly ApplicationDbContext dbContext;

        public SectorService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult<List<SectorDto>>> GetAllAsync(int labId, string userId)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<List<SectorDto>>.NotFound(LabQueries.LabNotFound);
            }

            var sectors = await this.dbContext.Sectors
                .AsNoTracking()
                .Where(s => s.LabId == labId && !s.IsDeleted)
                .OrderBy(s => s.Name)
                .Select(s => new SectorDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description,
                    ItemCount = s.Items.Count,
                    ToBuyCount = s.ShoppingListItems.Count(e => !e.IsPurchased && !e.IsRemoved)
                })
                .ToListAsync();

            return ServiceResult<List<SectorDto>>.Success(sectors);
        }

        public async Task<ServiceResult<SectorDto>> CreateAsync(int labId, string userId, CreateSectorDto dto)
        {
            var role = await this.dbContext.GetLabRoleAsync(labId, userId);

            if (role == null)
            {
                return ServiceResult<SectorDto>.NotFound(LabQueries.LabNotFound);
            }

            if (!LabPermissions.CanManageSectors(role.Value))
            {
                return ServiceResult<SectorDto>.Forbidden("Only owners and admins can add sectors.");
            }

            var name = dto.Name.Trim();

            var nameTaken = await this.dbContext.Sectors
                .AnyAsync(s => s.LabId == labId && !s.IsDeleted && s.Name == name);

            if (nameTaken)
            {
                return ServiceResult<SectorDto>.Invalid(
                    $"This lab already has a sector called '{name}'.", nameof(CreateSectorDto.Name));
            }

            var sector = new Sector
            {
                LabId = labId,
                Name = name,
                Description = ItemInventory.CleanOptional(dto.Description)
            };

            this.dbContext.Sectors.Add(sector);
            await this.dbContext.SaveChangesAsync();

            return ServiceResult<SectorDto>.Success(new SectorDto
            {
                Id = sector.Id,
                Name = sector.Name,
                Description = sector.Description
            });
        }

        public async Task<ServiceResult> DeleteAsync(int labId, int sectorId, string userId)
        {
            var role = await this.dbContext.GetLabRoleAsync(labId, userId);

            if (role == null)
            {
                return ServiceResult.NotFound(LabQueries.LabNotFound);
            }

            if (!LabPermissions.CanManageSectors(role.Value))
            {
                return ServiceResult.Forbidden("Only owners and admins can remove sectors.");
            }

            var sector = await this.dbContext.Sectors
                .FirstOrDefaultAsync(s => s.Id == sectorId && s.LabId == labId && !s.IsDeleted);

            if (sector == null)
            {
                return ServiceResult.NotFound("Sector not found.");
            }

            // Soft delete: the sector's items and to-buy entries are hidden because every query
            // only looks at sectors that are not deleted.
            sector.IsDeleted = true;
            sector.DeletedOn = DateTime.UtcNow;
            await this.dbContext.SaveChangesAsync();

            return ServiceResult.Success();
        }
    }
}
