using AccountManagement.Shared.DTOs;
using AuthService.Lambda.Services;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace AuthService.Lambda.Functions;

[ApiController]
[Route("auth")]
public class LogoutController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<LogoutController> _logger;

    public LogoutController(IAuthService authService, ILogger<LogoutController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromHeader] string authorization)
    {
        _logger.LogInformation("Logout endpoint called");

        try
        {
            var token = authorization?.Replace("Bearer ", "");
            var response = await _authService.LogoutAsync(token);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout");
            return StatusCode(500, new { success = false, message = "Logout failed" });
        }
    }
}