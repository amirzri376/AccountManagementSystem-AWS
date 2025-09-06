using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using AccountManagement.Shared.DTOs;
using UserService.Lambda.Services;

namespace UserService.Lambda.Functions;

[ApiController]
[Route("api/users/register")]
public class RegisterUserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<RegisterUserController> _logger;

    public RegisterUserController(
        IUserService userService,
        ILogger<RegisterUserController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> RegisterUser([FromBody] RegisterRequest request)
    {
        _logger.LogInformation("Processing registration request");

        try
        {
            // Validate request
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Delegate to service layer
            var result = await _userService.RegisterUserAsync(request);

            if (result.Success)
            {
                return CreatedAtAction(nameof(RegisterUser), new { id = result.UserId }, result);
            }
            else
            {
                return Conflict(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during user registration");
            return StatusCode(500, new RegisterResponse
            {
                Success = false,
                Message = "Registration failed - internal error"
            });
        }
    }
}