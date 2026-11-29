using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class Notification
{
    private Notification() { } // needed by EF Core

    public int Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public NotificationType Type { get; private set; }
    public int? EventId { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public static Notification Create(string userId, NotificationType type, string title, string message,
        int? eventId, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("A notification must belong to a user.");

        return new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Message = message,
            EventId = eventId,
            CreatedAtUtc = nowUtc
        };
    }

    public void MarkAsRead() => IsRead = true;
}
