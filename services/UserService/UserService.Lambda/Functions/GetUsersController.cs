using AccountManagement.Shared.DTOs;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Polly;
using UserService.Lambda.Data;
using UserService.Lambda.Services;
using System.Text.Json;

namespace UserService.Lambda.Functions;

[ApiController]
[Route("api/users/getusers")]
public class GetUsersController : ControllerBase
{
    private readonly UserDbContext _dbContext;
    private readonly ILogger<GetUsersController> _logger;
    private readonly IAmazonSimpleNotificationService _snsClient;
    private readonly IConfiguration _configuration;

    public GetUsersController(
        IAmazonSimpleNotificationService snsClient,
        IConfiguration configuration,
        UserDbContext dbContext,
        ILogger<GetUsersController> logger)
    {
        _snsClient = snsClient;
        _configuration = configuration;
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        try
        {
            _logger.LogInformation("Retrieving all users");

            var users = await _dbContext.Users
                .Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.Username,
                    u.FirstName,
                    u.LastName,
                    u.CreatedAt,
                    u.IsActive,
                    u.AuthUserId,
                    u.Role
                })
                .ToListAsync();

            _logger.LogInformation("Retrieved {Count} users", users.Count);
            await PublishUserListAccessedEvent(users.Count);

            return Ok(new
            {
                success = true,
                count = users.Count,
                users = users
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving users");
            return StatusCode(500, new
            {
                success = false,
                message = "Error retrieving users"
            });
        }
    }
    private async Task PublishUserListAccessedEvent(int userCount)
    {
        try
        {
            var userEvent = new
            {
                EventType = "UserListAccessed",
                Timestamp = DateTime.UtcNow,
                UserCount = userCount,
                Source = "UserService"
            };

            var topicArn = _configuration["AWS:SNS:UserEventsTopicArn"];
            var publishRequest = new PublishRequest
            {
                TopicArn = topicArn,
                Message = JsonSerializer.Serialize(userEvent),
                Subject = "User List Accessed Event"
            };

            await _snsClient.PublishAsync(publishRequest);
            _logger.LogInformation("Published UserListAccessed event for {UserCount} users", userCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish UserListAccessed event");
        }
    }
}