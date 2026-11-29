using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class WaitlistEntry
{
    private WaitlistEntry() { } // needed by EF Core

    public int Id { get; private set; }

    public int EventId { get; private set; }
    public Event? Event { get; set; }

    public string UserId { get; private set; } = string.Empty;
    public WaitlistStatus Status { get; private set; } = WaitlistStatus.Waiting;
    public DateTime JoinedAtUtc { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }

    public static WaitlistEntry Create(int eventId, string userId, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("A waitlist entry must belong to a user.");

        return new WaitlistEntry
        {
            EventId = eventId,
            UserId = userId,
            Status = WaitlistStatus.Waiting,
            JoinedAtUtc = nowUtc
        };
    }

    public void MarkPromoted(DateTime nowUtc)
    {
        if (Status != WaitlistStatus.Waiting)
            throw new DomainException("Only waiting entries can be promoted.");
        Status = WaitlistStatus.Promoted;
        ResolvedAtUtc = nowUtc;
    }

    public void Remove(DateTime nowUtc)
    {
        if (Status != WaitlistStatus.Waiting)
            throw new DomainException("Only waiting entries can be removed.");
        Status = WaitlistStatus.Removed;
        ResolvedAtUtc = nowUtc;
    }
}
