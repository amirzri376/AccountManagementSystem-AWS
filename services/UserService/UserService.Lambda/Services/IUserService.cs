using AccountManagement.Shared.DTOs;

namespace UserService.Lambda.Services;

public interface IUserService
{
    Task HandleUserRegisteredEventAsync(string eventData);
    Task<bool> UpdateProfilePictureUrlAsync(int userId, string profilePictureUrl);
    Task<string?> GetProfilePictureUrlAsync(int userId);
}
