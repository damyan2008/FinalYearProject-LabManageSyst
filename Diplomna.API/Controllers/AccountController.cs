using Diplomna.API.Extensions;
using Diplomna.Core.DTOs.Account;
using Diplomna.Data.Models;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService accountService;
        private readonly UserManager<ApplicationUser> userManager;

        public AccountController(IAccountService accountService, UserManager<ApplicationUser> userManager)
        {
            this.accountService = accountService;
            this.userManager = userManager;
        }

        // GET api/account/profile
        [HttpGet("profile")]
        public async Task<ActionResult<ProfileDto>> GetProfile()
        {
            var userId = this.userManager.GetUserId(this.User);
            var profile = userId == null ? null : await this.accountService.GetProfileAsync(userId);

            if (profile == null)
            {
                return this.Unauthorized();
            }

            return this.Ok(profile);
        }

        // PUT api/account/profile
        [HttpPut("profile")]
        public async Task<ActionResult<UserDto>> UpdateProfile(UpdateProfileDto dto)
        {
            var user = await this.userManager.GetUserAsync(this.User);

            if (user == null)
            {
                return this.Unauthorized();
            }

            var result = await this.accountService.UpdateProfileAsync(user, dto);

            if (!result.Succeeded)
            {
                result.AddToModelState(this.ModelState);
                return this.ValidationProblem(this.ModelState);
            }

            return this.Ok(UserDto.FromUser(user));
        }

        // PUT api/account/password
        [HttpPut("password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
        {
            var user = await this.userManager.GetUserAsync(this.User);

            if (user == null)
            {
                return this.Unauthorized();
            }

            var result = await this.accountService.ChangePasswordAsync(user, dto);

            if (!result.Succeeded)
            {
                result.AddToModelState(this.ModelState, passwordField: nameof(ChangePasswordDto.NewPassword));
                return this.ValidationProblem(this.ModelState);
            }

            return this.NoContent();
        }
    }
}
