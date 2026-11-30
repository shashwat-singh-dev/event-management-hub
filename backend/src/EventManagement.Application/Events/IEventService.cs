using EventManagement.Application.Common;

namespace EventManagement.Application.Events;

public interface IEventService
{
    /// <summary>Public listing: published events that have not finished yet.</summary>
    Task<PagedResult<EventSummaryDto>> SearchPublishedAsync(EventQuery query);

    /// <summary>Organiser sees their own events (all statuses); Super Admin sees everyone's.</summary>
    Task<PagedResult<EventSummaryDto>> SearchManagedAsync(EventQuery query, Actor actor);

    /// <summary>Drafts are visible only to the owner or an admin. actor is null for anonymous visitors.</summary>
    Task<EventDetailDto> GetByIdAsync(int id, Actor? actor);

    Task<EventDetailDto> CreateAsync(SaveEventRequest request, Actor actor);
    Task<EventDetailDto> UpdateAsync(int id, SaveEventRequest request, Actor actor);

    Task<EventDetailDto> PublishAsync(int id, Actor actor);
    Task<EventDetailDto> UnpublishAsync(int id, Actor actor);
    Task<EventDetailDto> CompleteAsync(int id, Actor actor);

    /// <summary>Cancels the event, cancels all its bookings and waitlist entries, and notifies those users.</summary>
    Task<EventDetailDto> CancelAsync(int id, Actor actor);

    /// <summary>Only drafts with no history can be deleted.</summary>
    Task DeleteAsync(int id, Actor actor);
}
