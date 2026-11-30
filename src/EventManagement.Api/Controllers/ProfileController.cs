using EventManagement.Api.Extensions;
using EventManagement.Application.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

/// <summary>The logged-in user's own profile (any role).</summary>
[ApiController]
[Authorize]
[Route("api/profile")]
public class ProfileController : ControllerBase
{
    private readonly IProfileService _profile;

    public ProfileController(IProfileService profile)
    {
        _profile = profile;
    }

    [HttpGet]
    public async Task<ActionResult<ProfileDto>> Get()
    {
        return Ok(await _profile.GetAsync(User.GetUserId()));
    }

    [HttpPut]
    public async Task<ActionResult<ProfileDto>> Update(UpdateProfileRequest request)
    {
        return Ok(await _profile.UpdateAsync(User.GetUserId(), request));
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        await _profile.ChangePasswordAsync(User.GetUserId(), request);
        return NoContent();
    }
}
