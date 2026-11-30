using EventManagement.Domain.Enums;

namespace EventManagement.Application.Bookings;

public class BookingDto
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public string EventLocation { get; set; } = string.Empty;
    public DateTime EventStartTimeUtc { get; set; }
    public DateTime EventEndTimeUtc { get; set; }
    public EventStatus EventStatus { get; set; }

    public BookingStatus Status { get; set; }
    public DateTime BookedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    /// <summary>Null until the organiser marks attendance.</summary>
    public AttendanceStatus? AttendanceStatus { get; set; }
}

public class BookingQuery
{
    /// <summary>true = only confirmed bookings for events that have not finished yet.</summary>
    public bool UpcomingOnly { get; set; }

    public BookingStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class WaitlistEntryDto
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventStartTimeUtc { get; set; }
    public DateTime JoinedAtUtc { get; set; }

    /// <summary>1 = next in line.</summary>
    public int Position { get; set; }
}

/// <summary>Tells the UI which button to show on an event page: Book, Join waitlist, or Cancel.</summary>
public class MyEventStatusDto
{
    public bool IsBooked { get; set; }
    public int? BookingId { get; set; }
    public bool IsOnWaitlist { get; set; }
    public int? WaitlistPosition { get; set; }
}
