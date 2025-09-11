using AccountManagement.Shared.DTOs;

namespace AuthService.Lambda.Services;

public interface IAuthService
{
    Task<RegisterResponse> RegisterUserAsync(RegisterRequest request);
    Task<LoginResponse> LoginAsync(AccountManagement.Shared.DTOs.LoginRequest request);
    Task<LogoutResponse> LogoutAsync(string token);
    Task<TokenRefreshResponse> RefreshTokenAsync(string refreshToken);
    Task HandleUserRegisteredEventAsync(string eventData);
}