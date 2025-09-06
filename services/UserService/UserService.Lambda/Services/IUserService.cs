using AccountManagement.Shared.DTOs;

namespace UserService.Lambda.Services;

public interface IUserService
{
    Task<RegisterResponse> RegisterUserAsync(RegisterRequest request);
}
