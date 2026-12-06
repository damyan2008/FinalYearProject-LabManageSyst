using Diplomna.Core.DTOs.Account;
using Diplomna.Data.Models;
using Microsoft.AspNetCore.Identity;

namespace Diplomna.Core.Services
{
    public interface IAccountService
    {
        Task<ProfileDto?> GetProfileAsync(string userId);

        Task<IdentityResult> UpdateProfileAsync(ApplicationUser user, UpdateProfileDto dto);

        Task<IdentityResult> ChangePasswordAsync(ApplicationUser user, ChangePasswordDto dto);
    }
}
