using EventManagement.Domain.Enums;

namespace EventManagement.Application.Reports;

public class EventReportDto
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public EventStatus Status { get; set; }
    public DateTime StartTimeUtc { get; set; }
    public int Capacity { get; set; }

    public int ConfirmedBookings { get; set; }
    public int CancelledBookings { get; set; }
    public int WaitlistWaiting { get; set; }
    public int WaitlistPromoted { get; set; }

    public int AttendancePresent { get; set; }
    public int AttendanceAbsent { get; set; }
    public int AttendanceNotMarked { get; set; }

    /// <summary>Confirmed bookings as a percentage of capacity.</summary>
    public double FillRatePercent { get; set; }

    /// <summary>Cancelled bookings as a percentage of all bookings ever made.</summary>
    public double CancellationRatePercent { get; set; }

    /// <summary>People marked Present as a percentage of confirmed bookings.</summary>
    public double AttendanceRatePercent { get; set; }
}

public class NamedCountDto
{
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class DailyCountDto
{
    public DateTime Date { get; set; }
    public int Count { get; set; }
}

public class TopEventDto
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int ConfirmedCount { get; set; }
    public int Capacity { get; set; }
}

public class DashboardDto
{
    public int TotalEvents { get; set; }
    public int UpcomingPublishedEvents { get; set; }
    public List<NamedCountDto> EventsByStatus { get; set; } = new();

    public int ConfirmedBookings { get; set; }
    public int CancelledBookings { get; set; }
    public int WaitlistWaiting { get; set; }

    public int AttendancePresent { get; set; }
    public int AttendanceAbsent { get; set; }

    /// <summary>Booked seats as a percentage of capacity, across published and completed events.</summary>
    public double FillRatePercent { get; set; }

    public List<TopEventDto> TopEvents { get; set; } = new();
    public List<NamedCountDto> BookingsByCategory { get; set; } = new();

    /// <summary>One entry per day for the last 14 days (zeros included), ready for a chart.</summary>
    public List<DailyCountDto> RegistrationsLast14Days { get; set; } = new();
}

public class UserStatsDto
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int InactiveUsers { get; set; }
    public List<NamedCountDto> UsersByRole { get; set; } = new();
}

public class AdminDashboardDto
{
    public DashboardDto Platform { get; set; } = new();
    public UserStatsDto Users { get; set; } = new();
}
