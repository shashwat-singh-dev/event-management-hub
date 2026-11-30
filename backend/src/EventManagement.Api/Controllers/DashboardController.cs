using EventManagement.Api.Authorization;
using EventManagement.Api.Extensions;
using EventManagement.Application.Reports;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IReportService _reports;

    public DashboardController(IReportService reports)
    {
        _reports = reports;
    }

    /// <summary>Statistics for the organiser's own events (a Super Admin sees all events).</summary>
    [HttpGet("organiser")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<DashboardDto>> Organiser()
    {
        return Ok(await _reports.GetDashboardAsync(User.ToActor()));
    }

    /// <summary>Platform-wide statistics and user counts.</summary>
    [HttpGet("admin")]
    [Authorize(Roles = Roles.SuperAdmin)]
    public async Task<ActionResult<AdminDashboardDto>> Admin()
    {
        return Ok(await _reports.GetAdminDashboardAsync());
    }
}
