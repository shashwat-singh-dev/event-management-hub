using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

/// <summary>
/// Smoke-test endpoint that proves role-based authorization is enforced on the server.
/// The real user-management endpoints (list users, assign roles, deactivate) will live here next.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class AdminController : ControllerBase
{
    [HttpGet("ping")]
    public IActionResult Ping() => Ok(new { message = "Super Admin access confirmed." });
}
