using Diplomna.Core.DTOs.Auth;
using Diplomna.Data.Models;
using Microsoft.AspNetCore.Identity;

namespace Diplomna.Core.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly SignInManager<ApplicationUser> signInManager;

        public AuthService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            this.userManager = userManager;
            this.signInManager = signInManager;
        }

        public async Task<(IdentityResult Result, ApplicationUser? User)> RegisterAsync(RegisterDto dto)
        {
            var user = new ApplicationUser
            {
                UserName = dto.UserName.Trim(),
                Email = dto.Email.Trim(),
                FirstName = NullIfEmpty(dto.FirstName),
                LastName = NullIfEmpty(dto.LastName)
            };

            var result = await this.userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
            {
                return (result, null);
            }

            await this.signInManager.SignInAsync(user, isPersistent: false);

            return (result, user);
        }

        public async Task<(SignInResult Result, ApplicationUser? User)> LoginAsync(LoginDto dto)
        {
            var login = dto.Login.Trim();

            var user = login.Contains('@')
                ? await this.userManager.FindByEmailAsync(login)
                : await this.userManager.FindByNameAsync(login);

            // A username may also contain '@', so fall back to the other lookup.
            user ??= login.Contains('@')
                ? await this.userManager.FindByNameAsync(login)
                : null;

            if (user == null)
            {
                return (SignInResult.Failed, null);
            }

            var result = await this.signInManager.PasswordSignInAsync(
                user, dto.Password, dto.RememberMe, lockoutOnFailure: true);

            return (result, result.Succeeded ? user : null);
        }

        public Task LogoutAsync()
            => this.signInManager.SignOutAsync();

        private static string? NullIfEmpty(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
