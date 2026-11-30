using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class AttendanceRecord
{
    private AttendanceRecord() { } // needed by EF Core

    public int Id { get; private set; }

    public int BookingId { get; private set; }
    public Booking? Booking { get; set; }

    public AttendanceStatus Status { get; private set; }
    public DateTime MarkedAtUtc { get; private set; }

    /// <summary>Identity user id of the organiser/admin who marked attendance.</summary>
    public string MarkedByUserId { get; private set; } = string.Empty;

    public static AttendanceRecord Create(int bookingId, AttendanceStatus status, string markedByUserId, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(markedByUserId))
            throw new DomainException("Attendance must be marked by a user.");

        return new AttendanceRecord
        {
            BookingId = bookingId,
            Status = status,
            MarkedByUserId = markedByUserId,
            MarkedAtUtc = nowUtc
        };
    }

    public void Update(AttendanceStatus status, string markedByUserId, DateTime nowUtc)
    {
        Status = status;
        MarkedByUserId = markedByUserId;
        MarkedAtUtc = nowUtc;
    }
}
