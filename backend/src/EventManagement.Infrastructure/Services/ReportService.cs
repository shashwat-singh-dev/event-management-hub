using EventManagement.Application.Common;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Reports;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _clock;

    public ReportService(AppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private DateTime Now() => _clock.GetUtcNow().UtcDateTime;

    // ------------------------------------------------------------------ one event

    public async Task<EventReportDto> GetEventReportAsync(int eventId, Actor actor)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId)
                 ?? throw new NotFoundException("Event not found.");

        if (!actor.IsAdmin && ev.OrganiserId != actor.UserId)
            throw new ForbiddenException("You can only view reports for your own events.");

        var confirmed = await _db.Bookings.CountAsync(b => b.EventId == eventId && b.Status == BookingStatus.Confirmed);
        var cancelled = await _db.Bookings.CountAsync(b => b.EventId == eventId && b.Status == BookingStatus.Cancelled);

        var waiting = await _db.WaitlistEntries.CountAsync(w => w.EventId == eventId && w.Status == WaitlistStatus.Waiting);
        var promoted = await _db.WaitlistEntries.CountAsync(w => w.EventId == eventId && w.Status == WaitlistStatus.Promoted);

        var present = await _db.AttendanceRecords.CountAsync(a =>
            a.Booking!.EventId == eventId && a.Booking.Status == BookingStatus.Confirmed && a.Status == AttendanceStatus.Present);
        var absent = await _db.AttendanceRecords.CountAsync(a =>
            a.Booking!.EventId == eventId && a.Booking.Status == BookingStatus.Confirmed && a.Status == AttendanceStatus.Absent);

        return new EventReportDto
        {
            EventId = ev.Id,
            Title = ev.Title,
            Status = ev.Status,
            StartTimeUtc = ev.StartTimeUtc,
            Capacity = ev.Capacity,
            ConfirmedBookings = confirmed,
            CancelledBookings = cancelled,
            WaitlistWaiting = waiting,
            WaitlistPromoted = promoted,
            AttendancePresent = present,
            AttendanceAbsent = absent,
            AttendanceNotMarked = Math.Max(0, confirmed - present - absent),
            FillRatePercent = Percent(confirmed, ev.Capacity),
            CancellationRatePercent = Percent(cancelled, confirmed + cancelled),
            AttendanceRatePercent = Percent(present, confirmed)
        };
    }

    // ------------------------------------------------------------------ dashboards

    public async Task<DashboardDto> GetDashboardAsync(Actor actor)
    {
        var now = Now();

        IQueryable<Event> events = _db.Events.AsNoTracking();
        IQueryable<Booking> bookings = _db.Bookings.AsNoTracking();
        IQueryable<WaitlistEntry> waitlist = _db.WaitlistEntries.AsNoTracking();
        IQueryable<AttendanceRecord> attendance = _db.AttendanceRecords.AsNoTracking()
            .Where(a => a.Booking!.Status == BookingStatus.Confirmed);

        // An organiser sees only their own events. A Super Admin sees everything.
        if (!actor.IsAdmin)
        {
            var userId = actor.UserId;
            events = events.Where(e => e.OrganiserId == userId);
            bookings = bookings.Where(b => b.Event!.OrganiserId == userId);
            waitlist = waitlist.Where(w => w.Event!.OrganiserId == userId);
            attendance = attendance.Where(a => a.Booking!.Event!.OrganiserId == userId);
        }

        var dashboard = new DashboardDto();

        dashboard.TotalEvents = await events.CountAsync();
        dashboard.UpcomingPublishedEvents = await events.CountAsync(e => e.Status == EventStatus.Published && e.EndTimeUtc > now);

        var statusCounts = await events
            .GroupBy(e => e.Status)
            .Select(g => new { Status = g.Key, Total = g.Count() })
            .ToListAsync();

        dashboard.EventsByStatus = Enum.GetValues<EventStatus>()
            .Select(s => new NamedCountDto
            {
                Name = s.ToString(),
                Count = statusCounts.Where(x => x.Status == s).Select(x => x.Total).FirstOrDefault()
            })
            .ToList();

        dashboard.ConfirmedBookings = await bookings.CountAsync(b => b.Status == BookingStatus.Confirmed);
        dashboard.CancelledBookings = await bookings.CountAsync(b => b.Status == BookingStatus.Cancelled);
        dashboard.WaitlistWaiting = await waitlist.CountAsync(w => w.Status == WaitlistStatus.Waiting);

        dashboard.AttendancePresent = await attendance.CountAsync(a => a.Status == AttendanceStatus.Present);
        dashboard.AttendanceAbsent = await attendance.CountAsync(a => a.Status == AttendanceStatus.Absent);

        var live = events.Where(e => e.Status == EventStatus.Published || e.Status == EventStatus.Completed);
        var seats = await live.SumAsync(e => (int?)e.Capacity) ?? 0;
        var booked = await live.SumAsync(e => (int?)e.ConfirmedCount) ?? 0;
        dashboard.FillRatePercent = Percent(booked, seats);

        dashboard.TopEvents = await live
            .OrderByDescending(e => e.ConfirmedCount).ThenBy(e => e.Id)
            .Take(5)
            .Select(e => new TopEventDto
            {
                EventId = e.Id,
                Title = e.Title,
                ConfirmedCount = e.ConfirmedCount,
                Capacity = e.Capacity
            })
            .ToListAsync();

        var byCategory = await bookings
            .Where(b => b.Status == BookingStatus.Confirmed)
            .GroupBy(b => b.Event!.Category!.Name)
            .Select(g => new { Name = g.Key, Total = g.Count() })
            .ToListAsync();

        dashboard.BookingsByCategory = byCategory
            .OrderByDescending(x => x.Total)
            .Select(x => new NamedCountDto { Name = x.Name, Count = x.Total })
            .ToList();

        // Bookings made per day over the last 14 days (grouped in memory so empty days show as zero).
        var from = now.Date.AddDays(-13);
        var created = await bookings.Where(b => b.BookedAtUtc >= from).Select(b => b.BookedAtUtc).ToListAsync();
        var perDay = created.GroupBy(d => d.Date).ToDictionary(g => g.Key, g => g.Count());

        dashboard.RegistrationsLast14Days = Enumerable.Range(0, 14)
            .Select(i => from.AddDays(i))
            .Select(day => new DailyCountDto
            {
                Date = DateTime.SpecifyKind(day, DateTimeKind.Utc),
                Count = perDay.TryGetValue(day, out var n) ? n : 0
            })
            .ToList();

        return dashboard;
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        var platform = await GetDashboardAsync(new Actor(string.Empty, IsAdmin: true));

        var total = await _db.Users.CountAsync();
        var active = await _db.Users.CountAsync(u => u.IsActive);

        var roleCounts = await _db.UserRoles
            .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
            .GroupBy(name => name)
            .Select(g => new { Name = g.Key, Total = g.Count() })
            .ToListAsync();

        return new AdminDashboardDto
        {
            Platform = platform,
            Users = new UserStatsDto
            {
                TotalUsers = total,
                ActiveUsers = active,
                InactiveUsers = total - active,
                UsersByRole = Roles.All
                    .Select(role => new NamedCountDto
                    {
                        Name = role,
                        Count = roleCounts.Where(x => x.Name == role).Select(x => x.Total).FirstOrDefault()
                    })
                    .ToList()
            }
        };
    }

    private static double Percent(double part, double whole) =>
        whole <= 0 ? 0 : Math.Round(part / whole * 100, 1);
}
