using EventManagement.Api.Extensions;
using EventManagement.Application.Bookings;
using EventManagement.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

/// <summary>Everything a logged-in user does about their own registrations and waitlist places.</summary>
[ApiController]
[Authorize]
[Route("api")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookings;

    public BookingsController(IBookingService bookings)
    {
        _bookings = bookings;
    }

    /// <summary>Register for an event.</summary>
    [HttpPost("events/{eventId:int}/book")]
    public async Task<ActionResult<BookingDto>> Book(int eventId)
    {
        var booking = await _bookings.BookAsync(eventId, User.GetUserId());
        return StatusCode(StatusCodes.Status201Created, booking);
    }

    /// <summary>My bookings. Use ?upcomingOnly=true for upcoming events; without it you get the full history, including cancelled bookings.</summary>
    [HttpGet("bookings/mine")]
    public async Task<ActionResult<PagedResult<BookingDto>>> Mine([FromQuery] BookingQuery query)
    {
        return Ok(await _bookings.GetMineAsync(query, User.GetUserId()));
    }

    /// <summary>Cancel one of my bookings.</summary>
    [HttpDelete("bookings/{id:int}")]
    public async Task<ActionResult<BookingDto>> Cancel(int id)
    {
        return Ok(await _bookings.CancelAsync(id, User.GetUserId()));
    }

    /// <summary>Am I booked or waitlisted for this event? Lets the page show the right button.</summary>
    [HttpGet("events/{eventId:int}/my-status")]
    public async Task<ActionResult<MyEventStatusDto>> MyStatus(int eventId)
    {
        return Ok(await _bookings.GetMyStatusAsync(eventId, User.GetUserId()));
    }

    [HttpPost("events/{eventId:int}/waitlist")]
    public async Task<ActionResult<WaitlistEntryDto>> JoinWaitlist(int eventId)
    {
        var entry = await _bookings.JoinWaitlistAsync(eventId, User.GetUserId());
        return StatusCode(StatusCodes.Status201Created, entry);
    }

    [HttpDelete("events/{eventId:int}/waitlist")]
    public async Task<IActionResult> LeaveWaitlist(int eventId)
    {
        await _bookings.LeaveWaitlistAsync(eventId, User.GetUserId());
        return NoContent();
    }

    [HttpGet("waitlist/mine")]
    public async Task<ActionResult<IReadOnlyList<WaitlistEntryDto>>> MyWaitlist()
    {
        return Ok(await _bookings.GetMyWaitlistAsync(User.GetUserId()));
    }
}
