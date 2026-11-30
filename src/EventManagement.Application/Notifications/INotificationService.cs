using EventManagement.Application.Common;

namespace EventManagement.Application.Notifications;

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetMineAsync(NotificationQuery query, string userId);
    Task<int> GetUnreadCountAsync(string userId);
    Task MarkReadAsync(int notificationId, string userId);
    Task MarkAllReadAsync(string userId);
}
