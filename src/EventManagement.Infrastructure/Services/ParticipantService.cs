using System.Text;
using EventManagement.Application.Common;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Participants;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class ParticipantService : IParticipantService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _clock;

    public ParticipantService(AppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PagedResult<ParticipantDto>> GetParticipantsAsync(int eventId, ParticipantQuery query, Actor actor)
    {
        await EnsureCanManageAsync(eventId, actor);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);

        var rows = BuildQuery(eventId, query.Status, query.Search);

        var total = await rows.CountAsync();
        var items = await rows.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResult<ParticipantDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<int> MarkAttendanceAsync(int eventId, MarkAttendanceRequest request, Actor actor)
    {
        var ev = await EnsureCanManageAsync(eventId, actor);

        // Deliberate choice: no "event must have started" rule, so attendance can be demonstrated on any live event.
        if (ev.Status is not (EventStatus.Published or EventStatus.Completed))
            throw new ConflictException("Attendance can only be recorded for published or completed events.");

        // If the same booking appears twice in the request, the last entry wins.
        var wanted = request.Items
            .GroupBy(i => i.BookingId)
            .Select(g => g.Last())
            .ToList();
        var ids = wanted.Select(i => i.BookingId).ToList();

        var bookings = await _db.Bookings
            .Where(b => b.EventId == eventId && ids.Contains(b.Id))
            .ToListAsync();

        if (bookings.Count != ids.Count)
            throw new AppValidationException("items", "One or more bookings do not belong to this event.");

        if (bookings.Any(b => b.Status != BookingStatus.Confirmed))
            throw new AppValidationException("items", "Attendance can only be recorded for confirmed bookings.");

        var existing = await _db.AttendanceRecords
            .Where(a => ids.Contains(a.BookingId))
            .ToDictionaryAsync(a => a.BookingId);

        var now = _clock.GetUtcNow().UtcDateTime;

        foreach (var item in wanted)
        {
            if (existing.TryGetValue(item.BookingId, out var record))
                record.Update(item.Status, actor.UserId, now);
            else
                _db.AttendanceRecords.Add(AttendanceRecord.Create(item.BookingId, item.Status, actor.UserId, now));
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Most likely two people marked the same booking at the same moment (unique index on BookingId).
            throw new ConflictException("Attendance was changed by someone else at the same time. Please try again.");
        }

        return wanted.Count;
    }

    public async Task<FileExport> ExportParticipantsCsvAsync(int eventId, Actor actor)
    {
        await EnsureCanManageAsync(eventId, actor);

        var rows = await BuildQuery(eventId, null, null).ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Booking ID,Name,Email,Booking status,Booked at (UTC),Cancelled at (UTC),Attendance");

        foreach (var p in rows)
        {
            sb.AppendLine(string.Join(",",
                p.BookingId.ToString(),
                Csv(p.FullName),
                Csv(p.Email),
                p.Status.ToString(),
                p.BookedAtUtc.ToString("yyyy-MM-dd HH:mm:ss"),
                p.CancelledAtUtc?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                p.AttendanceStatus?.ToString() ?? "Not marked"));
        }

        // A UTF-8 byte-order mark makes Excel show non-English names correctly.
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        var bytes = encoding.GetPreamble().Concat(encoding.GetBytes(sb.ToString())).ToArray();

        return new FileExport($"participants-event-{eventId}.csv", "text/csv", bytes);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<Event> EnsureCanManageAsync(int eventId, Actor actor)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId)
                 ?? throw new NotFoundException("Event not found.");

        if (!actor.IsAdmin && ev.OrganiserId != actor.UserId)
            throw new ForbiddenException("You can only manage your own events.");

        return ev;
    }

    private IQueryable<ParticipantDto> BuildQuery(int eventId, BookingStatus? status, string? search)
    {
        var bookings = _db.Bookings.AsNoTracking().Where(b => b.EventId == eventId);

        if (status is BookingStatus wantedStatus)
            bookings = bookings.Where(b => b.Status == wantedStatus);

        var joined = bookings.Join(_db.Users, b => b.UserId, u => u.Id, (b, u) => new { b, u });

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            joined = joined.Where(x => x.u.FullName.Contains(term) || (x.u.Email != null && x.u.Email.Contains(term)));
        }

        return joined
            .OrderBy(x => x.u.FullName).ThenBy(x => x.b.Id)
            .Select(x => new ParticipantDto
            {
                BookingId = x.b.Id,
                UserId = x.b.UserId,
                FullName = x.u.FullName,
                Email = x.u.Email ?? string.Empty,
                Status = x.b.Status,
                BookedAtUtc = x.b.BookedAtUtc,
                CancelledAtUtc = x.b.CancelledAtUtc,
                AttendanceStatus = x.b.Attendance != null ? (AttendanceStatus?)x.b.Attendance.Status : null,
                AttendanceMarkedAtUtc = x.b.Attendance != null ? (DateTime?)x.b.Attendance.MarkedAtUtc : null
            });
    }

    /// <summary>
    /// Escapes a value for CSV. Values starting with = + - @ are prefixed with an apostrophe so Excel
    /// treats them as text and cannot run them as a formula (CSV injection).
    /// </summary>
    private static string Csv(string? value)
    {
        var text = value ?? string.Empty;

        if (text.Length > 0 && "=+-@\t\r".Contains(text[0]))
            text = "'" + text;

        if (text.Contains(',') || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
            text = "\"" + text.Replace("\"", "\"\"") + "\"";

        return text;
    }
}
