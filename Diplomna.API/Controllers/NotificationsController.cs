using Diplomna.API.Extensions;
using Diplomna.Core.DTOs.Notifications;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            this.notificationService = notificationService;
        }

        // GET api/notifications
        [HttpGet]
        public async Task<ActionResult<List<NotificationDto>>> GetAll()
            => this.Ok(await this.notificationService.GetForUserAsync(this.User.GetUserId()));

        // GET api/notifications/unread-count  -> { count: 3 } for the bell badge
        [HttpGet("unread-count")]
        public async Task<ActionResult> GetUnreadCount()
            => this.Ok(new { count = await this.notificationService.GetUnreadCountAsync(this.User.GetUserId()) });

        // POST api/notifications/7/read
        [HttpPost("{id:int}/read")]
        public async Task<ActionResult> MarkAsRead(int id)
        {
            var result = await this.notificationService.MarkAsReadAsync(id, this.User.GetUserId());
            return result.Succeeded ? this.NoContent() : result.ToErrorResult(this);
        }

        // POST api/notifications/read-all
        [HttpPost("read-all")]
        public async Task<ActionResult> MarkAllAsRead()
        {
            await this.notificationService.MarkAllAsReadAsync(this.User.GetUserId());
            return this.NoContent();
        }
    }
}
