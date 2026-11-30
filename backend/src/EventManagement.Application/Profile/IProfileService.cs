namespace EventManagement.Application.Profile;

public interface IProfileService
{
    Task<ProfileDto> GetAsync(string userId);
    Task<ProfileDto> UpdateAsync(string userId, UpdateProfileRequest request);
    Task ChangePasswordAsync(string userId, ChangePasswordRequest request);
}
