using Diplomna.Core.Common;
using Diplomna.Core.DTOs.Notifications;

namespace Diplomna.Core.Services
{
    public interface INotificationService
    {
        /// <summary>
        /// The user's most recent notifications, newest first.
        /// </summary>
        Task<List<NotificationDto>> GetForUserAsync(string userId);

        Task<int> GetUnreadCountAsync(string userId);

        Task<ServiceResult> MarkAsReadAsync(int notificationId, string userId);

        Task MarkAllAsReadAsync(string userId);
    }
}
