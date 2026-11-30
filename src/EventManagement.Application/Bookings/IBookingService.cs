using EventManagement.Application.Common;

namespace EventManagement.Application.Bookings;

public interface IBookingService
{
    /// <summary>Registers the user. Rejects duplicates, closed events and full events.</summary>
    Task<BookingDto> BookAsync(int eventId, string userId);

    /// <summary>Cancels the user's own booking and hands the seat to the next person on the waitlist, if any.</summary>
    Task<BookingDto> CancelAsync(int bookingId, string userId);

    Task<PagedResult<BookingDto>> GetMineAsync(BookingQuery query, string userId);

    Task<MyEventStatusDto> GetMyStatusAsync(int eventId, string userId);

    Task<WaitlistEntryDto> JoinWaitlistAsync(int eventId, string userId);
    Task LeaveWaitlistAsync(int eventId, string userId);
    Task<IReadOnlyList<WaitlistEntryDto>> GetMyWaitlistAsync(string userId);
}
