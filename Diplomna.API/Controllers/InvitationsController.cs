using Diplomna.API.Extensions;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    /// <summary>
    /// The invited user answering an invitation.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class InvitationsController : ControllerBase
    {
        private readonly IInvitationService invitationService;

        public InvitationsController(IInvitationService invitationService)
        {
            this.invitationService = invitationService;
        }

        // POST api/invitations/12/accept  -> { labId: 5 }
        [HttpPost("{id:int}/accept")]
        public async Task<ActionResult> Accept(int id)
        {
            var result = await this.invitationService.AcceptAsync(id, this.User.GetUserId());
            return result.Succeeded ? this.Ok(new { labId = result.Value }) : result.ToErrorResult(this);
        }

        // POST api/invitations/12/decline
        [HttpPost("{id:int}/decline")]
        public async Task<ActionResult> Decline(int id)
        {
            var result = await this.invitationService.DeclineAsync(id, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }
    }
}
