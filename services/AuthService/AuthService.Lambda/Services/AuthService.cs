using AccountManagement.Shared.DTOs;
using AccountManagement.Shared.Events;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using AuthService.Lambda.Data;
using AuthService.Lambda.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using BCrypt.Net;

namespace AuthService.Lambda.Services;

public class AuthService : IAuthService
{
    private readonly IAmazonSimpleNotificationService _snsClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;
    private readonly AuthDbContext _dbContext;

    public AuthService(
        IAmazonSimpleNotificationService snsClient,
        IConfiguration configuration,
        ILogger<AuthService> logger,
        AuthDbContext dbContext)
    {
        _snsClient = snsClient;
        _configuration = configuration;
        _logger = logger;
        _dbContext = dbContext;
    }

    public async Task<RegisterResponse> RegisterUserAsync(RegisterRequest request)
    {
        _logger.LogInformation("Processing registration request for user: {Email}", request.Email);

        try
        {
            // 1. Check for existing user
            var existingUser = await _dbContext.AuthUsers
                .FirstOrDefaultAsync(u => u.Email == request.Email || u.Username == request.Username);

            if (existingUser != null)
            {
                _logger.LogWarning("User already exists: {Email}", request.Email);
                return new RegisterResponse
                {
                    Success = false,
                    Message = "Registration failed - email or username already in use"
                };
            }

            // 2. Hash the password
            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);

            // 3. Create AuthUser
            var authUser = new AuthUser
            {
                Email = request.Email,
                PasswordHash = hashedPassword,
                Username = request.Username,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Role = "User",
                IsActive = true
            };

            _dbContext.AuthUsers.Add(authUser);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("User registered successfully: {Email}", request.Email);

            // 4. Publish event to UserService
            await PublishUserRegisteredEvent(authUser);

            return new RegisterResponse
            {
                Success = true,
                Message = "User registered successfully",
                UserId = authUser.Id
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

    public async Task<LoginResponse> LoginAsync(AccountManagement.Shared.DTOs.LoginRequest request)
    {
        _logger.LogInformation("Processing local login request for user: {Email}", request.Email);

        try
        {
            // 1. Find user in AuthUsers table
            var authUser = await _dbContext.AuthUsers
                .FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);

            if (authUser == null)
            {
                _logger.LogWarning("User not found or inactive: {Email}", request.Email);
                // Fire-and-forget audit logging for failed attempts
                _ = Task.Run(() => LogAuthenticationEventAsync(null, "login_failed", 
                    $"User not found or inactive: {request.Email}", false));
                
                return new LoginResponse
                {
                    Success = false,
                    Message = "Invalid email or password"
                };
            }

            // 2. Verify password
            if (!BCrypt.Net.BCrypt.Verify(request.Password, authUser.PasswordHash))
            {
                _logger.LogWarning("Invalid password for user: {Email}", request.Email);
                // Fire-and-forget audit logging for failed attempts
                _ = Task.Run(() => LogAuthenticationEventAsync(authUser.Id, "login_failed", 
                    $"Invalid password for user: {request.Email}", false));
                
                return new LoginResponse
                {
                    Success = false,
                    Message = "Invalid email or password"
                };
            }

            // 3. Generate JWT token
            var token = GenerateJwtToken(authUser);
            var refreshToken = GenerateRefreshToken();

            // 4. Log successful login
            await LogAuthenticationEventAsync(authUser.Id, "user_login", 
                $"User logged in successfully: {request.Email}", true);

            _logger.LogInformation("Login successful for user: {Email}", request.Email);

            return new LoginResponse
            {
                Success = true,
                Message = "Login successful",
                Token = token,
                RefreshToken = refreshToken,
                RedirectUrl = "" // No redirect needed for local auth
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login for user: {Email}", request.Email);
            await LogAuthenticationEventAsync(null, "login_error", 
                $"Login error for user {request.Email}: {ex.Message}", false);
            
            return new LoginResponse
            {
                Success = false,
                Message = "Login failed due to system error"
            };
        }
    }

    public async Task<LogoutResponse> LogoutAsync(string token)
    {
        _logger.LogInformation("Processing logout request");

        try
        {
            // 1. Validate JWT token and extract user info
            var userEmail = GetUserEmailFromJwtToken(token);
            
            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("Logout attempt with invalid JWT token");
                await LogAuthenticationEventAsync(null, "logout_failed", 
                    "Logout attempt with invalid JWT token", false);
                
                return new LogoutResponse
                {
                    Success = false,
                    Message = "Invalid token"
                };
            }

            // 2. Find AuthUser for logging purposes
            var authUser = await _dbContext.AuthUsers
                .FirstOrDefaultAsync(u => u.Email == userEmail && u.IsActive);

            // 3. Log successful logout
            if (authUser != null)
            {
                await LogAuthenticationEventAsync(authUser.Id, "user_logout", 
                    $"User logged out successfully: {userEmail}", true);
            }
            else
            {
                await LogAuthenticationEventAsync(null, "user_logout", 
                    $"User logged out successfully (no AuthUser found): {userEmail}", true);
            }

            _logger.LogInformation("Logout successful for user: {Email}", userEmail);

        return new LogoutResponse
        {
            Success = true,
            Message = "Logout successful"
        };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout");
            await LogAuthenticationEventAsync(null, "logout_error", 
                $"Logout error: {ex.Message}", false);
            
            return new LogoutResponse
            {
                Success = false,
                Message = "Logout failed due to system error"
            };
        }
    }

    public async Task<TokenRefreshResponse> RefreshTokenAsync(string refreshToken)
    {
        _logger.LogInformation("Processing token refresh request");

        try
        {
            // Refresh tokens are not implemented for local authentication
            
            _logger.LogWarning("Token refresh attempted - not implemented for local authentication");
            await LogAuthenticationEventAsync(null, "token_refresh_failed", 
                "Token refresh attempted - not implemented for local authentication", false);
            
            return new TokenRefreshResponse
            {
                Success = false,
                Message = "Token refresh is not implemented for local authentication."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during token refresh");
            await LogAuthenticationEventAsync(null, "token_refresh_error", 
                $"Token refresh error: {ex.Message}", false);
            
            return new TokenRefreshResponse
            {
                Success = false,
                Message = "Token refresh failed due to system error"
            };
        }
    }

    public async Task HandleUserRegisteredEventAsync(string eventData)
    {
        _logger.LogInformation("Received user registration event - this method is no longer used");
        // This method is no longer needed since AuthService now handles registration directly
        await Task.CompletedTask;
    }

    private async Task SetupDefaultPermissionsAsync(int authUserId, string role)
    {
        var defaultPermissions = GetDefaultPermissionsForRole(role);
        
        foreach (var permission in defaultPermissions)
        {
            var userPermission = new UserPermission
            {
                AuthUserId = authUserId,
                PermissionName = permission.PermissionName,
                Resource = permission.Resource,
                Action = permission.Action,
                IsActive = true
            };

            _dbContext.UserPermissions.Add(userPermission);
        }

        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Set up {Count} default permissions for user {AuthUserId}", 
            defaultPermissions.Count, authUserId);
    }

    private List<(string PermissionName, string Resource, string Action)> GetDefaultPermissionsForRole(string role)
    {
        return role.ToLower() switch
        {
            "admin" => new List<(string, string, string)>
            {
                ("read:users", "users", "read"),
                ("write:users", "users", "write"),
                ("delete:users", "users", "delete"),
                ("read:orders", "orders", "read"),
                ("write:orders", "orders", "write"),
                ("delete:orders", "orders", "delete")
            },
            "user" => new List<(string, string, string)>
            {
                ("read:own_profile", "profile", "read"),
                ("write:own_profile", "profile", "write"),
                ("read:own_orders", "orders", "read"),
                ("write:own_orders", "orders", "write")
            },
            _ => new List<(string, string, string)>
            {
                ("read:own_profile", "profile", "read")
            }
        };
    }

    private async Task LogAuthenticationEventAsync(int? authUserId, string eventType, string description, bool isSuccess)
    {
        try
        {
            var auditLog = new AuditLog
            {
                AuthUserId = authUserId,
                EventType = eventType,
                Description = description,
                IsSuccess = isSuccess,
                Timestamp = DateTime.UtcNow
            };

            _dbContext.AuditLogs.Add(auditLog);
            await _dbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Log audit failure but don't fail the main operation
            _logger.LogWarning(ex, "Failed to log authentication event: {EventType}", eventType);
        }
    }

    private string GenerateJwtToken(AuthUser authUser)
    {
        var secretKey = _configuration["JWT:SecretKey"] ?? Environment.GetEnvironmentVariable("JWT_SECRET_KEY");
        var issuer = _configuration["JWT:Issuer"];
        var audience = _configuration["JWT:Audience"];
        var expirationMinutes = int.Parse(_configuration["JWT:AccessTokenExpirationMinutes"] ?? "60");

        if (string.IsNullOrEmpty(secretKey))
        {
            throw new InvalidOperationException("JWT SecretKey is not configured");
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, authUser.Id.ToString()),
            new Claim(ClaimTypes.Email, authUser.Email),
            new Claim(ClaimTypes.Role, authUser.Role),
            new Claim("username", authUser.Username),
            new Claim("first_name", authUser.FirstName),
            new Claim("last_name", authUser.LastName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expirationMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string GenerateRefreshToken()
    {
        var randomBytes = new byte[32];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomBytes);
        }
        return Convert.ToBase64String(randomBytes);
    }

    private string? GetUserEmailFromJwtToken(string token)
    {
        try
        {
            // Decode JWT token to get user email
            var handler = new JwtSecurityTokenHandler();
            var jsonToken = handler.ReadJwtToken(token);
            
            // Get email from token claims
            var emailClaim = jsonToken.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email || x.Type == "email");
            return emailClaim?.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting email from JWT token");
            return null;
        }
    }






    private async Task PublishUserRegisteredEvent(AuthUser authUser)
    {
        _logger.LogInformation("Publishing user registration event for user: {Email}", authUser.Email);
        
        try
        {
            var userEvent = new UserRegisteredEvent
            {
                UserId = authUser.Id,
                Email = authUser.Email,
                Username = authUser.Username,
                FirstName = authUser.FirstName,
                LastName = authUser.LastName,
                Role = authUser.Role,
                Source = "AuthService"
            };

            var topicArn = _configuration["AWS:SNS:UserEventsTopicArn"];
            _logger.LogInformation("SNS Topic ARN: {TopicArn}", topicArn);
            
            var publishRequest = new PublishRequest
            {
                TopicArn = topicArn,
                Message = JsonSerializer.Serialize(userEvent),
                Subject = "User Registration Event"
            };

            _logger.LogInformation("Sending SNS message: {Message}", publishRequest.Message);
            await _snsClient.PublishAsync(publishRequest);
            _logger.LogInformation("SNS event published successfully for user: {Email}", authUser.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish SNS event for user: {Email}", authUser.Email);
            throw; // Re-throw to be caught by the main try-catch
        }
    }
}
