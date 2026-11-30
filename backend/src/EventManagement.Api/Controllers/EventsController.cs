using EventManagement.Api.Authorization;
using EventManagement.Api.Extensions;
using EventManagement.Application.Common;
using EventManagement.Application.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly IEventService _events;

    public EventsController(IEventService events)
    {
        _events = events;
    }

    /// <summary>Public list of upcoming published events. Supports search, category, date range, availability and paging.</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<EventSummaryDto>>> Search([FromQuery] EventQuery query)
    {
        return Ok(await _events.SearchPublishedAsync(query));
    }

    /// <summary>The organiser's own events (or all events for a Super Admin), in every status.</summary>
    [HttpGet("manage")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<PagedResult<EventSummaryDto>>> Manage([FromQuery] EventQuery query)
    {
        return Ok(await _events.SearchManagedAsync(query, User.ToActor()));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<EventDetailDto>> GetById(int id)
    {
        return Ok(await _events.GetByIdAsync(id, User.ToActorOrNull()));
    }

    [HttpPost]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<EventDetailDto>> Create(SaveEventRequest request)
    {
        var created = await _events.CreateAsync(request, User.ToActor());
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<EventDetailDto>> Update(int id, SaveEventRequest request)
    {
        return Ok(await _events.UpdateAsync(id, request, User.ToActor()));
    }

    [HttpPost("{id:int}/publish")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<EventDetailDto>> Publish(int id)
    {
        return Ok(await _events.PublishAsync(id, User.ToActor()));
    }

    [HttpPost("{id:int}/unpublish")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<EventDetailDto>> Unpublish(int id)
    {
        return Ok(await _events.UnpublishAsync(id, User.ToActor()));
    }

    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<EventDetailDto>> Complete(int id)
    {
        return Ok(await _events.CompleteAsync(id, User.ToActor()));
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<EventDetailDto>> Cancel(int id)
    {
        return Ok(await _events.CancelAsync(id, User.ToActor()));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<IActionResult> Delete(int id)
    {
        await _events.DeleteAsync(id, User.ToActor());
        return NoContent();
    }
}
