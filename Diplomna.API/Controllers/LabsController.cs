using Diplomna.API.Extensions;
using Diplomna.Core.DTOs.Labs;
using Diplomna.Core.DTOs.Users;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class LabsController : ControllerBase
    {
        private readonly ILabService labService;
        private readonly IUserService userService;

        public LabsController(ILabService labService, IUserService userService)
        {
            this.labService = labService;
            this.userService = userService;
        }

        // GET api/labs  -> the labs the current user is a member of
        [HttpGet]
        public async Task<ActionResult<List<LabListItemDto>>> GetMine()
            => this.Ok(await this.labService.GetMyLabsAsync(this.User.GetUserId()));

        // POST api/labs
        [HttpPost]
        public async Task<ActionResult> Create(CreateLabDto dto)
        {
            var labId = await this.labService.CreateAsync(this.User.GetUserId(), dto);
            return this.CreatedAtAction(nameof(this.GetDetails), new { id = labId }, new { id = labId });
        }

        // GET api/labs/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<LabDetailsDto>> GetDetails(int id)
        {
            var result = await this.labService.GetDetailsAsync(id, this.User.GetUserId());
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // GET api/labs/5/invitable-users?query=jo  -> username suggestions for the invite box
        [HttpGet("{id:int}/invitable-users")]
        public async Task<ActionResult<List<UserSuggestionDto>>> SearchInvitableUsers(int id, [FromQuery] string? query)
        {
            var result = await this.userService.SearchInvitableAsync(id, this.User.GetUserId(), query ?? string.Empty);
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // POST api/labs/5/invitations
        [HttpPost("{id:int}/invitations")]
        public async Task<ActionResult<PendingInvitationDto>> Invite(int id, InviteUserDto dto)
        {
            var result = await this.labService.InviteAsync(id, this.User.GetUserId(), dto.UserName);
            return result.Succeeded ? this.Ok(result.Value) : result.ToErrorResult(this);
        }

        // DELETE api/labs/5/invitations/12
        [HttpDelete("{id:int}/invitations/{invitationId:int}")]
        public async Task<ActionResult> CancelInvitation(int id, int invitationId)
        {
            var result = await this.labService.CancelInvitationAsync(id, invitationId, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }

        // PUT api/labs/5/members/{userId}/role
        [HttpPut("{id:int}/members/{userId}/role")]
        public async Task<ActionResult> ChangeRole(int id, string userId, ChangeRoleDto dto)
        {
            var result = await this.labService.ChangeRoleAsync(id, userId, dto.Role!.Value, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }

        // DELETE api/labs/5  -> soft delete, owners only
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            var result = await this.labService.DeleteAsync(id, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }

        // POST api/labs/5/leave
        [HttpPost("{id:int}/leave")]
        public async Task<ActionResult> Leave(int id)
        {
            var result = await this.labService.LeaveAsync(id, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }

        // DELETE api/labs/5/members/{userId}
        [HttpDelete("{id:int}/members/{userId}")]
        public async Task<ActionResult> RemoveMember(int id, string userId)
        {
            var result = await this.labService.RemoveMemberAsync(id, userId, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }
    }
}
