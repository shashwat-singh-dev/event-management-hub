using EventManagement.Api.Authorization;
using EventManagement.Api.Extensions;
using EventManagement.Application.Common;
using EventManagement.Application.Participants;
using EventManagement.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

/// <summary>What an organiser (or Super Admin) does with an event's registrations: list, attendance, report, export.</summary>
[ApiController]
[Authorize(Roles = RoleGroups.Managers)]
[Route("api/events/{eventId:int}")]
public class EventOperationsController : ControllerBase
{
    private readonly IParticipantService _participants;
    private readonly IReportService _reports;

    public EventOperationsController(IParticipantService participants, IReportService reports)
    {
        _participants = participants;
        _reports = reports;
    }

    [HttpGet("participants")]
    public async Task<ActionResult<PagedResult<ParticipantDto>>> Participants(int eventId, [FromQuery] ParticipantQuery query)
    {
        return Ok(await _participants.GetParticipantsAsync(eventId, query, User.ToActor()));
    }

    [HttpGet("participants/export")]
    public async Task<IActionResult> Export(int eventId)
    {
        var file = await _participants.ExportParticipantsCsvAsync(eventId, User.ToActor());
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>Mark one or many bookings Present/Absent in a single call.</summary>
    [HttpPut("attendance")]
    public async Task<IActionResult> MarkAttendance(int eventId, MarkAttendanceRequest request)
    {
        var updated = await _participants.MarkAttendanceAsync(eventId, request, User.ToActor());
        return Ok(new { updated });
    }

    [HttpGet("report")]
    public async Task<ActionResult<EventReportDto>> Report(int eventId)
    {
        return Ok(await _reports.GetEventReportAsync(eventId, User.ToActor()));
    }
}
