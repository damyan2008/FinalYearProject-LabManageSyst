using Diplomna.API.Extensions;
using Diplomna.Core.DTOs.Account;
using Diplomna.Core.DTOs.Auth;
using Diplomna.Data.Models;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService authService;
        private readonly UserManager<ApplicationUser> userManager;

        public AuthController(IAuthService authService, UserManager<ApplicationUser> userManager)
        {
            this.authService = authService;
            this.userManager = userManager;
        }

        // POST api/auth/register
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<ActionResult<UserDto>> Register(RegisterDto dto)
        {
            var (result, user) = await this.authService.RegisterAsync(dto);

            if (!result.Succeeded)
            {
                result.AddToModelState(this.ModelState);
                return this.ValidationProblem(this.ModelState);
            }

            return this.Ok(UserDto.FromUser(user!));
        }

        // POST api/auth/login
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<UserDto>> Login(LoginDto dto)
        {
            var (result, user) = await this.authService.LoginAsync(dto);

            if (result.IsLockedOut)
            {
                return this.Problem(
                    "Too many failed attempts. Try again in a few minutes.",
                    statusCode: StatusCodes.Status423Locked);
            }

            if (!result.Succeeded)
            {
                return this.Problem(
                    "Invalid email/username or password.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            return this.Ok(UserDto.FromUser(user!));
        }

        // POST api/auth/logout
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await this.authService.LogoutAsync();
            return this.NoContent();
        }

        // GET api/auth/me  -> 200 with the user if the cookie is valid, otherwise 401
        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<UserDto>> Me()
        {
            var user = await this.userManager.GetUserAsync(this.User);

            if (user == null)
            {
                return this.Unauthorized();
            }

            return this.Ok(UserDto.FromUser(user));
        }
    }
}
