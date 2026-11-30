using EventManagement.Application.Common;

namespace EventManagement.Application.Reports;

public interface IReportService
{
    /// <summary>Registration and attendance report for one event (owner or Super Admin).</summary>
    Task<EventReportDto> GetEventReportAsync(int eventId, Actor actor);

    /// <summary>Statistics for the organiser's own events. A Super Admin gets statistics for all events.</summary>
    Task<DashboardDto> GetDashboardAsync(Actor actor);

    /// <summary>Platform-wide statistics plus user counts (Super Admin only).</summary>
    Task<AdminDashboardDto> GetAdminDashboardAsync();
}
