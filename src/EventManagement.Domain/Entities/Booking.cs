using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class Booking
{
    private Booking() { } // needed by EF Core

    public int Id { get; private set; }

    public int EventId { get; private set; }
    public Event? Event { get; set; }

    /// <summary>Identity user id of the participant.</summary>
    public string UserId { get; private set; } = string.Empty;

    public BookingStatus Status { get; private set; } = BookingStatus.Confirmed;
    public DateTime BookedAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }

    public AttendanceRecord? Attendance { get; set; }

    public static Booking Create(int eventId, string userId, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("A booking must belong to a user.");

        return new Booking
        {
            EventId = eventId,
            UserId = userId,
            Status = BookingStatus.Confirmed,
            BookedAtUtc = nowUtc
        };
    }

    public void Cancel(DateTime nowUtc)
    {
        if (Status == BookingStatus.Cancelled)
            throw new DomainException("This booking is already cancelled.");

        Status = BookingStatus.Cancelled;
        CancelledAtUtc = nowUtc;
    }
}
