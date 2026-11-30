using EventManagement.Application.Common;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Events;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class EventService : IEventService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _clock;

    public EventService(AppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private DateTime Now() => _clock.GetUtcNow().UtcDateTime;

    // ------------------------------------------------------------------ queries

    public async Task<PagedResult<EventSummaryDto>> SearchPublishedAsync(EventQuery query)
    {
        var now = Now();

        var q = _db.Events.AsNoTracking()
            .Where(e => e.Status == EventStatus.Published && e.EndTimeUtc > now);
        q = ApplyFilters(q, query);

        return await PageAsync(q.OrderBy(e => e.StartTimeUtc).ThenBy(e => e.Id), query, includeOrganiser: false);
    }

    public async Task<PagedResult<EventSummaryDto>> SearchManagedAsync(EventQuery query, Actor actor)
    {
        var q = _db.Events.AsNoTracking().AsQueryable();

        if (!actor.IsAdmin)
            q = q.Where(e => e.OrganiserId == actor.UserId);

        if (query.Status is EventStatus status)
            q = q.Where(e => e.Status == status);

        q = ApplyFilters(q, query);

        return await PageAsync(q.OrderByDescending(e => e.StartTimeUtc).ThenBy(e => e.Id), query, includeOrganiser: true);
    }

    public async Task<EventDetailDto> GetByIdAsync(int id, Actor? actor)
    {
        var ev = await _db.Events.AsNoTracking()
                     .Include(e => e.Category)
                     .FirstOrDefaultAsync(e => e.Id == id)
                 ?? throw new NotFoundException("Event not found.");

        var canManage = actor is not null && (actor.IsAdmin || actor.UserId == ev.OrganiserId);

        // Drafts are private. We answer "not found" so their existence is not revealed.
        if (ev.Status == EventStatus.Draft && !canManage)
            throw new NotFoundException("Event not found.");

        var organiserName = await _db.Users
            .Where(u => u.Id == ev.OrganiserId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync() ?? "Unknown";

        return ToDetail(ev, organiserName, Now(), canManage);
    }

    // ------------------------------------------------------------------ commands

    public async Task<EventDetailDto> CreateAsync(SaveEventRequest request, Actor actor)
    {
        await EnsureCategoryExistsAsync(request.CategoryId);

        var ev = Event.Create(
            request.Title, request.Description, request.Location, request.CategoryId,
            ToUtc(request.StartTimeUtc), ToUtc(request.EndTimeUtc), ToUtc(request.RegistrationDeadlineUtc),
            request.Capacity, request.WaitlistEnabled, actor.UserId, Now());

        _db.Events.Add(ev);
        await SaveAsync();

        return await GetByIdAsync(ev.Id, actor);
    }

    public async Task<EventDetailDto> UpdateAsync(int id, SaveEventRequest request, Actor actor)
    {
        var ev = await LoadForManageAsync(id, actor);
        await EnsureCategoryExistsAsync(request.CategoryId);

        ev.Update(
            request.Title, request.Description, request.Location, request.CategoryId,
            ToUtc(request.StartTimeUtc), ToUtc(request.EndTimeUtc), ToUtc(request.RegistrationDeadlineUtc),
            request.Capacity, request.WaitlistEnabled, Now());

        await SaveAsync();
        return await GetByIdAsync(id, actor);
    }

    public async Task<EventDetailDto> PublishAsync(int id, Actor actor)
    {
        var ev = await LoadForManageAsync(id, actor);
        ev.Publish(Now());
        await SaveAsync();
        return await GetByIdAsync(id, actor);
    }

    public async Task<EventDetailDto> UnpublishAsync(int id, Actor actor)
    {
        var ev = await LoadForManageAsync(id, actor);
        ev.Unpublish(Now());
        await SaveAsync();
        return await GetByIdAsync(id, actor);
    }

    public async Task<EventDetailDto> CompleteAsync(int id, Actor actor)
    {
        var ev = await LoadForManageAsync(id, actor);
        ev.Complete(Now());
        await SaveAsync();
        return await GetByIdAsync(id, actor);
    }

    public async Task<EventDetailDto> CancelAsync(int id, Actor actor)
    {
        var ev = await LoadForManageAsync(id, actor);
        var now = Now();

        // Everything below succeeds together or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        ev.Cancel(now);

        var bookings = await _db.Bookings
            .Where(b => b.EventId == id && b.Status == BookingStatus.Confirmed)
            .ToListAsync();

        foreach (var booking in bookings)
        {
            booking.Cancel(now);
            ev.ReleaseSeat();
            _db.Notifications.Add(Notification.Create(
                booking.UserId, NotificationType.EventCancelled,
                "Event cancelled", $"\"{ev.Title}\" has been cancelled by the organiser.", ev.Id, now));
        }

        var waiting = await _db.WaitlistEntries
            .Where(w => w.EventId == id && w.Status == WaitlistStatus.Waiting)
            .ToListAsync();

        foreach (var entry in waiting)
        {
            entry.Remove(now);
            _db.Notifications.Add(Notification.Create(
                entry.UserId, NotificationType.EventCancelled,
                "Event cancelled", $"\"{ev.Title}\" has been cancelled. You were on its waitlist.", ev.Id, now));
        }

        await SaveAsync();
        await transaction.CommitAsync();

        return await GetByIdAsync(id, actor);
    }

    public async Task DeleteAsync(int id, Actor actor)
    {
        var ev = await LoadForManageAsync(id, actor);

        if (ev.Status != EventStatus.Draft)
            throw new ConflictException("Only draft events can be deleted. Cancel the event instead.");

        var hasHistory =
            await _db.Bookings.AnyAsync(b => b.EventId == id) ||
            await _db.WaitlistEntries.AnyAsync(w => w.EventId == id) ||
            await _db.Notifications.AnyAsync(n => n.EventId == id);

        if (hasHistory)
            throw new ConflictException("This event has booking history and cannot be deleted. Cancel it instead.");

        _db.Events.Remove(ev);
        await SaveAsync();
    }

    // ------------------------------------------------------------------ helpers

    private async Task<Event> LoadForManageAsync(int id, Actor actor)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id)
                 ?? throw new NotFoundException("Event not found.");

        if (!actor.IsAdmin && ev.OrganiserId != actor.UserId)
            throw new ForbiddenException("You can only manage your own events.");

        return ev;
    }

    private async Task EnsureCategoryExistsAsync(int categoryId)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == categoryId))
            throw new AppValidationException("categoryId", "The selected category does not exist.");
    }

    private async Task SaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // The RowVersion check detected that someone else changed the same event meanwhile.
            throw new ConflictException("This event was just changed by someone else. Please reload and try again.");
        }
    }

    private static IQueryable<Event> ApplyFilters(IQueryable<Event> q, EventQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(e => e.Title.Contains(term) || e.Location.Contains(term) || e.Description.Contains(term));
        }

        if (query.CategoryId is int categoryId)
            q = q.Where(e => e.CategoryId == categoryId);

        if (query.FromUtc is DateTime fromValue)
        {
            var fromUtc = ToUtc(fromValue);
            q = q.Where(e => e.StartTimeUtc >= fromUtc);
        }

        if (query.ToUtc is DateTime toValue)
        {
            var toUtc = ToUtc(toValue);
            q = q.Where(e => e.StartTimeUtc <= toUtc);
        }

        if (query.OnlyAvailable)
            q = q.Where(e => e.ConfirmedCount < e.Capacity);

        return q;
    }

    private async Task<PagedResult<EventSummaryDto>> PageAsync(
        IQueryable<Event> ordered, EventQuery query, bool includeOrganiser)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var total = await ordered.CountAsync();

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EventSummaryDto
            {
                Id = e.Id,
                Title = e.Title,
                Location = e.Location,
                CategoryId = e.CategoryId,
                CategoryName = e.Category != null ? e.Category.Name : string.Empty,
                StartTimeUtc = e.StartTimeUtc,
                EndTimeUtc = e.EndTimeUtc,
                Capacity = e.Capacity,
                ConfirmedCount = e.ConfirmedCount,
                SeatsLeft = e.Capacity - e.ConfirmedCount,
                WaitlistEnabled = e.WaitlistEnabled,
                Status = e.Status,
                OrganiserId = e.OrganiserId
            })
            .ToListAsync();

        if (includeOrganiser && items.Count > 0)
        {
            var ids = items.Select(i => i.OrganiserId).Distinct().ToList();
            var names = await _db.Users
                .Where(u => ids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName);

            foreach (var item in items)
                item.OrganiserName = names.TryGetValue(item.OrganiserId, out var name) ? name : "Unknown";
        }

        return new PagedResult<EventSummaryDto>
        {
            Items = items,
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }

    private static EventDetailDto ToDetail(Event e, string organiserName, DateTime now, bool canManage) => new()
    {
        Id = e.Id,
        Title = e.Title,
        Description = e.Description,
        Location = e.Location,
        CategoryId = e.CategoryId,
        CategoryName = e.Category?.Name ?? string.Empty,
        StartTimeUtc = e.StartTimeUtc,
        EndTimeUtc = e.EndTimeUtc,
        RegistrationDeadlineUtc = e.RegistrationDeadlineUtc,
        Capacity = e.Capacity,
        ConfirmedCount = e.ConfirmedCount,
        SeatsLeft = e.SeatsLeft,
        IsFull = e.IsFull,
        WaitlistEnabled = e.WaitlistEnabled,
        Status = e.Status,
        IsRegistrationOpen = e.IsOpenForRegistration(now),
        OrganiserId = e.OrganiserId,
        OrganiserName = organiserName,
        CanManage = canManage,
        CreatedAtUtc = e.CreatedAtUtc
    };

    /// <summary>
    /// Normalises incoming times to UTC. Times ending in Z are kept; times with an offset are converted;
    /// times with no offset are assumed to already be UTC (so the server's time zone never matters).
    /// </summary>
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static DateTime? ToUtc(DateTime? value) => value.HasValue ? ToUtc(value.Value) : null;
}
