using EventManagement.Application.Bookings;
using EventManagement.Application.Common;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

/// <summary>
/// Booking rules. The important idea: seats are taken with ONE atomic SQL statement,
///   UPDATE Events SET ConfirmedCount = ConfirmedCount + 1 WHERE Id = @id AND ConfirmedCount &lt; Capacity
/// SQL Server locks the row while it runs, so when 10 people grab the last 3 seats at the same moment,
/// exactly 3 updates succeed and 7 affect zero rows. The booking row is saved in the same transaction,
/// and a unique index on (event, user) stops duplicates even if two requests race.
/// </summary>
public class BookingService : IBookingService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _clock;

    public BookingService(AppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private DateTime Now() => _clock.GetUtcNow().UtcDateTime;

    // ------------------------------------------------------------------ book

    public async Task<BookingDto> BookAsync(int eventId, string userId)
    {
        var now = Now();
        var ev = await LoadVisibleEventAsync(eventId);

        if (!ev.IsOpenForRegistration(now))
            throw new ConflictException("Registration for this event is closed.");

        await EnsureNotAlreadyRegisteredAsync(eventId, userId);

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Take one seat, but only if one is left. This is the overbooking protection.
        var reserved = await _db.Events
            .Where(e => e.Id == eventId && e.Status == EventStatus.Published && e.ConfirmedCount < e.Capacity)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.ConfirmedCount, e => e.ConfirmedCount + 1));

        if (reserved == 0)
        {
            throw new ConflictException(ev.WaitlistEnabled
                ? "This event is full. You can join the waitlist."
                : "This event is full.");
        }

        var booking = Booking.Create(eventId, userId, now);
        _db.Bookings.Add(booking);
        _db.Notifications.Add(Notification.Create(
            userId, NotificationType.BookingConfirmed, "Booking confirmed",
            $"You are registered for \"{ev.Title}\".", eventId, now));

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Two requests from the same user raced. Leaving this method rolls back the seat we reserved.
            throw new ConflictException("You are already registered for this event.");
        }

        await transaction.CommitAsync();
        return await GetBookingDtoAsync(booking.Id);
    }

    // ------------------------------------------------------------------ cancel

    public async Task<BookingDto> CancelAsync(int bookingId, string userId)
    {
        var now = Now();

        var booking = await _db.Bookings.AsNoTracking()
                          .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId)
                      ?? throw new NotFoundException("Booking not found.");

        if (booking.Status == BookingStatus.Cancelled)
            throw new ConflictException("This booking is already cancelled.");

        var ev = await _db.Events.AsNoTracking().FirstAsync(e => e.Id == booking.EventId);
        if (ev.StartTimeUtc <= now)
            throw new ConflictException("This event has already started, so the booking can no longer be cancelled.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Claim the cancellation atomically so a double-click cannot release the seat twice.
        var claimed = await _db.Bookings
            .Where(b => b.Id == bookingId && b.Status == BookingStatus.Confirmed)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Status, BookingStatus.Cancelled)
                .SetProperty(b => b.CancelledAtUtc, (DateTime?)now));

        if (claimed == 0)
            throw new ConflictException("This booking is already cancelled.");

        // If someone is waiting, the seat goes straight to them (the count stays the same,
        // so a new visitor cannot jump the queue). Otherwise the seat is released.
        var handedOff = await TryHandOffSeatAsync(ev, now);
        if (!handedOff)
        {
            await _db.Events
                .Where(e => e.Id == ev.Id && e.ConfirmedCount > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.ConfirmedCount, e => e.ConfirmedCount - 1));
        }

        _db.Notifications.Add(Notification.Create(
            userId, NotificationType.BookingCancelled, "Booking cancelled",
            $"Your registration for \"{ev.Title}\" has been cancelled.", ev.Id, now));

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return await GetBookingDtoAsync(bookingId);
    }

    /// <summary>Gives the freed seat to the first person on the waitlist. Returns false if nobody is waiting.</summary>
    private async Task<bool> TryHandOffSeatAsync(Event ev, DateTime now)
    {
        if (ev.Status != EventStatus.Published || ev.StartTimeUtc <= now)
            return false;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var nextId = await _db.WaitlistEntries
                .Where(w => w.EventId == ev.Id && w.Status == WaitlistStatus.Waiting)
                .OrderBy(w => w.JoinedAtUtc).ThenBy(w => w.Id)
                .Select(w => (int?)w.Id)
                .FirstOrDefaultAsync();

            if (nextId is null)
                return false;

            // Claim the entry atomically. If another cancellation grabbed it first, try the next person.
            var claimed = await _db.WaitlistEntries
                .Where(w => w.Id == nextId && w.Status == WaitlistStatus.Waiting)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(w => w.Status, WaitlistStatus.Promoted)
                    .SetProperty(w => w.ResolvedAtUtc, (DateTime?)now));

            if (claimed == 0)
                continue;

            var promotedUserId = await _db.WaitlistEntries
                .Where(w => w.Id == nextId)
                .Select(w => w.UserId)
                .FirstAsync();

            _db.Bookings.Add(Booking.Create(ev.Id, promotedUserId, now));
            _db.Notifications.Add(Notification.Create(
                promotedUserId, NotificationType.WaitlistPromoted, "A seat opened up for you",
                $"Good news! You are now registered for \"{ev.Title}\".", ev.Id, now));

            return true;
        }

        return false;
    }

    // ------------------------------------------------------------------ queries

    public async Task<PagedResult<BookingDto>> GetMineAsync(BookingQuery query, string userId)
    {
        var now = Now();
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var q = _db.Bookings.AsNoTracking().Where(b => b.UserId == userId);

        if (query.Status is BookingStatus status)
            q = q.Where(b => b.Status == status);

        IOrderedQueryable<Booking> ordered;
        if (query.UpcomingOnly)
        {
            q = q.Where(b => b.Status == BookingStatus.Confirmed && b.Event!.EndTimeUtc > now);
            ordered = q.OrderBy(b => b.Event!.StartTimeUtc).ThenBy(b => b.Id);
        }
        else
        {
            ordered = q.OrderByDescending(b => b.BookedAtUtc).ThenByDescending(b => b.Id);
        }

        var total = await ordered.CountAsync();
        var items = await ProjectBookings(ordered.Skip((page - 1) * pageSize).Take(pageSize)).ToListAsync();

        return new PagedResult<BookingDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<MyEventStatusDto> GetMyStatusAsync(int eventId, string userId)
    {
        var bookingId = await _db.Bookings
            .Where(b => b.EventId == eventId && b.UserId == userId && b.Status == BookingStatus.Confirmed)
            .Select(b => (int?)b.Id)
            .FirstOrDefaultAsync();

        var waiting = await ProjectWaitlist(_db.WaitlistEntries.AsNoTracking()
                .Where(w => w.EventId == eventId && w.UserId == userId && w.Status == WaitlistStatus.Waiting))
            .FirstOrDefaultAsync();

        return new MyEventStatusDto
        {
            IsBooked = bookingId.HasValue,
            BookingId = bookingId,
            IsOnWaitlist = waiting is not null,
            WaitlistPosition = waiting?.Position
        };
    }

    // ------------------------------------------------------------------ waitlist

    public async Task<WaitlistEntryDto> JoinWaitlistAsync(int eventId, string userId)
    {
        var now = Now();
        var ev = await LoadVisibleEventAsync(eventId);

        if (!ev.IsOpenForRegistration(now))
            throw new ConflictException("Registration for this event is closed.");
        if (!ev.WaitlistEnabled)
            throw new ConflictException("This event does not have a waitlist.");
        if (!ev.IsFull)
            throw new ConflictException("Seats are still available. Please book directly instead of joining the waitlist.");

        await EnsureNotAlreadyRegisteredAsync(eventId, userId);

        var entry = WaitlistEntry.Create(eventId, userId, now);
        _db.WaitlistEntries.Add(entry);
        _db.Notifications.Add(Notification.Create(
            userId, NotificationType.WaitlistJoined, "You are on the waitlist",
            $"\"{ev.Title}\" is full. We will register you automatically if a seat opens up.", eventId, now));

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new ConflictException("You are already on the waitlist for this event.");
        }

        return await ProjectWaitlist(_db.WaitlistEntries.AsNoTracking().Where(w => w.Id == entry.Id)).FirstAsync();
    }

    public async Task LeaveWaitlistAsync(int eventId, string userId)
    {
        var now = Now();

        var removed = await _db.WaitlistEntries
            .Where(w => w.EventId == eventId && w.UserId == userId && w.Status == WaitlistStatus.Waiting)
            .ExecuteUpdateAsync(s => s
                .SetProperty(w => w.Status, WaitlistStatus.Removed)
                .SetProperty(w => w.ResolvedAtUtc, (DateTime?)now));

        if (removed == 0)
            throw new NotFoundException("You are not on the waitlist for this event.");
    }

    public async Task<IReadOnlyList<WaitlistEntryDto>> GetMyWaitlistAsync(string userId)
    {
        return await ProjectWaitlist(_db.WaitlistEntries.AsNoTracking()
                .Where(w => w.UserId == userId && w.Status == WaitlistStatus.Waiting)
                .OrderBy(w => w.JoinedAtUtc))
            .ToListAsync();
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Loads the event. Drafts are private, so they look like "not found".</summary>
    private async Task<Event> LoadVisibleEventAsync(int eventId)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev is null || ev.Status == EventStatus.Draft)
            throw new NotFoundException("Event not found.");
        return ev;
    }

    private async Task EnsureNotAlreadyRegisteredAsync(int eventId, string userId)
    {
        if (await _db.Bookings.AnyAsync(b =>
                b.EventId == eventId && b.UserId == userId && b.Status == BookingStatus.Confirmed))
            throw new ConflictException("You are already registered for this event.");

        if (await _db.WaitlistEntries.AnyAsync(w =>
                w.EventId == eventId && w.UserId == userId && w.Status == WaitlistStatus.Waiting))
            throw new ConflictException("You are already on the waitlist. You will be registered automatically when a seat opens.");
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 };

    private Task<BookingDto> GetBookingDtoAsync(int bookingId) =>
        ProjectBookings(_db.Bookings.AsNoTracking().Where(b => b.Id == bookingId)).FirstAsync();

    private static IQueryable<BookingDto> ProjectBookings(IQueryable<Booking> q) =>
        q.Select(b => new BookingDto
        {
            Id = b.Id,
            EventId = b.EventId,
            EventTitle = b.Event!.Title,
            EventLocation = b.Event.Location,
            EventStartTimeUtc = b.Event.StartTimeUtc,
            EventEndTimeUtc = b.Event.EndTimeUtc,
            EventStatus = b.Event.Status,
            Status = b.Status,
            BookedAtUtc = b.BookedAtUtc,
            CancelledAtUtc = b.CancelledAtUtc,
            AttendanceStatus = b.Attendance != null ? (AttendanceStatus?)b.Attendance.Status : null
        });

    private IQueryable<WaitlistEntryDto> ProjectWaitlist(IQueryable<WaitlistEntry> q) =>
        q.Select(w => new WaitlistEntryDto
        {
            Id = w.Id,
            EventId = w.EventId,
            EventTitle = w.Event!.Title,
            EventStartTimeUtc = w.Event.StartTimeUtc,
            JoinedAtUtc = w.JoinedAtUtc,
            // Position = how many people are waiting ahead of (and including) this entry.
            Position = _db.WaitlistEntries.Count(x =>
                x.EventId == w.EventId &&
                x.Status == WaitlistStatus.Waiting &&
                (x.JoinedAtUtc < w.JoinedAtUtc || (x.JoinedAtUtc == w.JoinedAtUtc && x.Id <= w.Id)))
        });
}
