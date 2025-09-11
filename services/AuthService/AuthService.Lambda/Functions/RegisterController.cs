using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using AuthService.Lambda.Services;
using AccountManagement.Shared.DTOs;

namespace AuthService.Lambda.Functions;

[ApiController]
[Route("auth")]
public class RegisterController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<RegisterController> _logger;

    public RegisterController(IAuthService authService, ILogger<RegisterController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        _logger.LogInformation("Register endpoint called for user: {Email}", request.Email);

        try
        {
            var response = await _authService.RegisterUserAsync(request);
            
            if (response.Success)
            {
                return Ok(response);
            }
            else
            {
                return BadRequest(response);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during registration for user: {Email}", request.Email);
            return StatusCode(500, new { success = false, message = "Registration failed" });
        }
    }
}

