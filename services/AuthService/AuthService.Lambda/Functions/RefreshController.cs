using AccountManagement.Shared.DTOs;
using AuthService.Lambda.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace AuthService.Lambda.Functions;

[ApiController]
[Route("auth")]
public class RefreshController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<RefreshController> _logger;

    public RefreshController(IAuthService authService, ILogger<RefreshController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshToken([FromBody] TokenRefreshRequest request)
    {
        _logger.LogInformation("Token refresh endpoint called");

        try
        {
            var response = await _authService.RefreshTokenAsync(request.RefreshToken);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during token refresh");
            return StatusCode(500, new { success = false, message = "Token refresh failed" });
        }
    }
}