using Diplomna.Core.DTOs.Auth;
using Diplomna.Data.Models;
using Microsoft.AspNetCore.Identity;

namespace Diplomna.Core.Services
{
    public interface IAuthService
    {
        /// <summary>
        /// Creates the user and signs them in (sets the auth cookie).
        /// </summary>
        Task<(IdentityResult Result, ApplicationUser? User)> RegisterAsync(RegisterDto dto);

        /// <summary>
        /// Signs in with email or username. On success the auth cookie is set.
        /// </summary>
        Task<(SignInResult Result, ApplicationUser? User)> LoginAsync(LoginDto dto);

        Task LogoutAsync();
    }
}
