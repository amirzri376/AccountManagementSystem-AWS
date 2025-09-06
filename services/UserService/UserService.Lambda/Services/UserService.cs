using System.Text.Json;
using System.Text;
using System.Net.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using AccountManagement.Shared.DTOs;
using AccountManagement.Shared.Events;
using UserService.Lambda.Data;
using UserService.Lambda.Models;
using UserService.Lambda.Serialization;
using Microsoft.EntityFrameworkCore;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;

namespace UserService.Lambda.Services;

public class UserService : IUserService
{
    private readonly UserDbContext _dbContext;
    private readonly IAmazonSimpleNotificationService _snsClient;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<UserService> _logger;

    public UserService(
        UserDbContext dbContext,
        IAmazonSimpleNotificationService snsClient,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<UserService> logger)
    {
        _dbContext = dbContext;
        _snsClient = snsClient;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<RegisterResponse> RegisterUserAsync(RegisterRequest request)
    {
        _logger.LogInformation("Processing registration request");

        try
        {
            // 1. Check for existing user
            var conflictResult = await CheckForExistingUser(request);
            if (conflictResult != null) return conflictResult;

            // 2. Create Okta user
            var oktaUserId = await CreateOktaUserAsync(request);

            // 3. Save to database
            var localUser = await SaveUserToDatabase(request, oktaUserId);

            // 4. Publish event
            await PublishUserRegisteredEvent(localUser);

            return new RegisterResponse
            {
                Success = true,
                Message = "User registered successfully",
                UserId = localUser.Id
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during user registration");
            return new RegisterResponse
            {
                Success = false,
                Message = "Registration failed - internal error"
            };
        }
    }

    private async Task<RegisterResponse?> CheckForExistingUser(RegisterRequest request)
    {
        var existingUser = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email || u.Username == request.Username);

        if (existingUser != null)
        {
            var conflictMessage = existingUser.Email == request.Email
                ? "Email already exists"
                : "Username already exists";
            return new RegisterResponse
            {
                Success = false,
                Message = conflictMessage
            };
        }

        return null;
    }

    private async Task<string> CreateOktaUserAsync(RegisterRequest request)
    {
        var client = _httpClientFactory.CreateClient("Okta");

        var payload = new
        {
            profile = new { firstName = request.FirstName, lastName = request.LastName, email = request.Email, login = request.Email },
            credentials = new { password = new { value = request.Password } }
        };

        var json = JsonSerializer.Serialize(payload);
        using var httpContent = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync("/api/v1/users?activate=true", httpContent);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Okta API error: {body}");
        }

        using var jsonDoc = JsonDocument.Parse(body);
        if (!jsonDoc.RootElement.TryGetProperty("id", out var idProp))
            throw new InvalidOperationException("Okta response missing user id");

        return idProp.GetString()!;
    }

    private async Task<User> SaveUserToDatabase(RegisterRequest request, string oktaUserId)
    {
        var localUser = new User
        {
            OktaUserId = oktaUserId,
            Username = request.Username,
            Email = request.Email,
            Role = "User"
        };

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            _dbContext.Users.Add(localUser);
            await _dbContext.SaveChangesAsync();
        });

        return localUser;
    }

    private async Task PublishUserRegisteredEvent(User user)
    {
        var userEvent = new UserRegisteredEvent
        {
            UserId = user.Id,
            OktaUserId = user.OktaUserId,
            Email = user.Email,
            Username = user.Username,
            Role = user.Role,
            Source = "UserService"
        };

        var topicArn = _configuration["AWS:SNS:UserEventsTopicArn"];
        var publishRequest = new PublishRequest
        {
            TopicArn = topicArn,
            Message = JsonSerializer.Serialize(userEvent, ApiJsonContext.Default.UserRegisteredEvent),
            Subject = "User Registration Event"
        };

        await _snsClient.PublishAsync(publishRequest);
    }
}
