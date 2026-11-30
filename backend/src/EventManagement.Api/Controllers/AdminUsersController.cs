using EventManagement.Api.Extensions;
using EventManagement.Application.Common;
using EventManagement.Application.Users;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

/// <summary>User and role management. Super Admin only.</summary>
[ApiController]
[Authorize(Roles = Roles.SuperAdmin)]
[Route("api/admin")]
public class AdminUsersController : ControllerBase
{
    private readonly IUserAdminService _users;

    public AdminUsersController(IUserAdminService users)
    {
        _users = users;
    }

    [HttpGet("users")]
    public async Task<ActionResult<PagedResult<UserDto>>> List([FromQuery] UserQuery query)
    {
        return Ok(await _users.ListAsync(query));
    }

    [HttpGet("users/{id}")]
    public async Task<ActionResult<UserDto>> Get(string id)
    {
        return Ok(await _users.GetAsync(id));
    }

    [HttpPost("users")]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request)
    {
        var created = await _users.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("users/{id}")]
    public async Task<ActionResult<UserDto>> Update(string id, UpdateUserRequest request)
    {
        return Ok(await _users.UpdateAsync(id, request));
    }

    [HttpPut("users/{id}/role")]
    public async Task<ActionResult<UserDto>> AssignRole(string id, AssignRoleRequest request)
    {
        return Ok(await _users.AssignRoleAsync(id, request.Role, User.GetUserId()));
    }

    [HttpPost("users/{id}/activate")]
    public async Task<ActionResult<UserDto>> Activate(string id)
    {
        return Ok(await _users.SetActiveAsync(id, true, User.GetUserId()));
    }

    [HttpPost("users/{id}/deactivate")]
    public async Task<ActionResult<UserDto>> Deactivate(string id)
    {
        return Ok(await _users.SetActiveAsync(id, false, User.GetUserId()));
    }

    /// <summary>Sets a random temporary password and returns it once. Share it with the user securely.</summary>
    [HttpPost("users/{id}/reset-password")]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var temporaryPassword = await _users.ResetPasswordAsync(id, User.GetUserId());
        return Ok(new { temporaryPassword });
    }

    [HttpPost("users/{id}/unlock")]
    public async Task<ActionResult<UserDto>> Unlock(string id)
    {
        return Ok(await _users.UnlockAsync(id));
    }

    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetRoles()
    {
        return Ok(await _users.GetRolesAsync());
    }
}
