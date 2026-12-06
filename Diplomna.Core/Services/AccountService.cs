using Diplomna.Data;
using Diplomna.Core.DTOs.Account;
using Diplomna.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    public class AccountService : IAccountService
    {
        private readonly ApplicationDbContext dbContext;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly SignInManager<ApplicationUser> signInManager;

        public AccountService(
            ApplicationDbContext dbContext,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            this.dbContext = dbContext;
            this.userManager = userManager;
            this.signInManager = signInManager;
        }

        public async Task<ProfileDto?> GetProfileAsync(string userId)
        {
            var user = await this.userManager.FindByIdAsync(userId);

            if (user == null)
            {
                return null;
            }

            var labs = await this.dbContext.LabMembers
                .AsNoTracking()
                .Where(lm => lm.UserId == userId && !lm.Lab.IsDeleted)
                .OrderBy(lm => lm.Lab.Name)
                .Select(lm => new LabSummaryDto
                {
                    Id = lm.LabId,
                    Name = lm.Lab.Name,
                    IsRestricted = lm.Lab.IsRestricted,
                    Role = lm.Role.ToString(),
                    JoinedOn = lm.JoinedOn
                })
                .ToListAsync();

            return new ProfileDto
            {
                Id = user.Id,
                UserName = user.UserName!,
                Email = user.Email!,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Labs = labs
            };
        }

        public async Task<IdentityResult> UpdateProfileAsync(ApplicationUser user, UpdateProfileDto dto)
        {
            var newEmail = dto.Email.Trim();

            if (!string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            {
                user.EmailConfirmed = false;
            }

            user.FirstName = NullIfEmpty(dto.FirstName);
            user.LastName = NullIfEmpty(dto.LastName);
            user.UserName = dto.UserName.Trim();
            user.Email = newEmail;

            // UpdateAsync validates (unique username/email, allowed characters),
            // normalizes the username/email and saves everything in one go.
            var result = await this.userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                // Re-issue the cookie so it carries the new username.
                await this.signInManager.RefreshSignInAsync(user);
            }

            return result;
        }

        public async Task<IdentityResult> ChangePasswordAsync(ApplicationUser user, ChangePasswordDto dto)
        {
            var result = await this.userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);

            if (result.Succeeded)
            {
                // Changing the password rotates the security stamp; keep this session logged in.
                await this.signInManager.RefreshSignInAsync(user);
            }

            return result;
        }

        private static string? NullIfEmpty(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
