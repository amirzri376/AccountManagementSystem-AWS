using System.Text.Json;
using Microsoft.Extensions.Logging;
using AccountManagement.Shared.Events;
using UserService.Lambda.Data;
using UserService.Lambda.Models;
using Microsoft.EntityFrameworkCore;

namespace UserService.Lambda.Services;

public class UserService : IUserService
{
    private readonly UserDbContext _dbContext;
    private readonly ILogger<UserService> _logger;

    public UserService(
        UserDbContext dbContext,
        ILogger<UserService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }


    public async Task HandleUserRegisteredEventAsync(string eventData)
    {
        _logger.LogInformation("Received user registration event from AuthService");

        try
        {
            var userEvent = JsonSerializer.Deserialize<UserRegisteredEvent>(eventData, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            _logger.LogInformation("Creating user profile for: {Email}", userEvent.Email);

            // 1. Check if user profile already exists
            var existingUser = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == userEvent.Email);

            if (existingUser != null)
            {
                _logger.LogInformation("User profile already exists for: {Email}", userEvent.Email);
                return;
            }

            // 2. Create user profile
            var user = new User
            {
                AuthUserId = userEvent.UserId, // Link to AuthService user
                Username = userEvent.Username,
                Email = userEvent.Email,
                FirstName = userEvent.FirstName,
                LastName = userEvent.LastName,
                Role = userEvent.Role,
                IsActive = true
            };

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("User profile created successfully for: {Email}", userEvent.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling user registration event from AuthService");
            throw;
        }
    }

    // Old registration methods removed - registration is now handled by AuthService

    public async Task<bool> UpdateProfilePictureUrlAsync(int userId, string profilePictureUrl)
    {
        try
        {
            _logger.LogInformation("Updating profile picture URL for user {UserId}", userId);

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.AuthUserId == userId);

            if (user == null)
            {
                _logger.LogWarning("User not found for AuthUserId: {UserId}", userId);
                return false;
            }

            user.ProfilePictureUrl = profilePictureUrl;
            user.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Profile picture URL updated successfully for user {UserId}", userId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating profile picture URL for user {UserId}", userId);
            return false;
        }
    }

    public async Task<string?> GetProfilePictureUrlAsync(int userId)
    {
        try
        {
            _logger.LogInformation("Getting profile picture URL for user {UserId}", userId);

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.AuthUserId == userId);

            if (user == null)
            {
                _logger.LogWarning("User not found for AuthUserId: {UserId}", userId);
                return null;
            }

            return user.ProfilePictureUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile picture URL for user {UserId}", userId);
            return null;
        }
    }
}
