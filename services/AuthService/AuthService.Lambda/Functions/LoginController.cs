using AccountManagement.Shared.DTOs;
using AuthService.Lambda.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;


namespace AuthService.Lambda.Functions;

[ApiController]
[Route("auth")]
public class LoginController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<LoginController> _logger;

    public LoginController(IAuthService authService, ILogger<LoginController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] AccountManagement.Shared.DTOs.LoginRequest request)
    {
        _logger.LogInformation("Login endpoint called for user: {Email}", request.Email);

        try
        {
            var response = await _authService.LoginAsync(request);
            
            // For local authentication, return the response directly
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login for user: {Email}", request.Email);
            return StatusCode(500, new { success = false, message = "Login failed" });
        }
    }

}