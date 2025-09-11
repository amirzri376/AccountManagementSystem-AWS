using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using UserService.Lambda.Services;
using System.ComponentModel.DataAnnotations;

namespace UserService.Lambda.Functions;

public class UpdateProfilePictureUrlRequest
{
    public string ProfilePictureUrl { get; set; } = string.Empty;
}

[ApiController]
[Route("api/users/profile-picture")]
public class ProfilePictureController : ControllerBase
{
    private readonly IS3Service _s3Service;
    private readonly IUserService _userService;
    private readonly ILogger<ProfilePictureController> _logger;

    public ProfilePictureController(IS3Service s3Service, IUserService userService, ILogger<ProfilePictureController> logger)
    {
        _s3Service = s3Service;
        _userService = userService;
        _logger = logger;
    }

    [HttpPost("upload-url")]
    public async Task<IActionResult> GetUploadUrl([FromBody] UploadUrlRequest request)
    {
        try
        {
            _logger.LogInformation("Generating upload URL for user {UserId}, file {FileName}", request.UserId, request.FileName);

            // Validate file type
            if (!IsValidImageFile(request.FileName))
            {
                return BadRequest(new { success = false, message = "Invalid file type. Only images are allowed." });
            }

            // Validate file size (max 5MB)
            if (request.FileSize > 5 * 1024 * 1024)
            {
                return BadRequest(new { success = false, message = "File size too large. Maximum 5MB allowed." });
            }

            var uploadUrl = await _s3Service.GeneratePresignedUploadUrlAsync(
                request.UserId, 
                request.FileName, 
                request.ContentType
            );

            return Ok(new
            {
                success = true,
                uploadUrl = uploadUrl,
                fileName = request.FileName,
                userId = request.UserId,
                expiresIn = 900 // 15 minutes in seconds
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating upload URL for user {UserId}", request.UserId);
            return StatusCode(500, new { success = false, message = "Error generating upload URL" });
        }
    }

    [HttpGet("download-url/{userId}/{fileName}")]
    public async Task<IActionResult> GetDownloadUrl(string userId, string fileName)
    {
        try
        {
            _logger.LogInformation("Generating download URL for user {UserId}, file {FileName}", userId, fileName);

            var downloadUrl = await _s3Service.GetPresignedDownloadUrlAsync(userId, fileName);

            return Ok(new
            {
                success = true,
                downloadUrl = downloadUrl,
                expiresIn = 3600 // 1 hour in seconds
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating download URL for user {UserId}, file {FileName}", userId, fileName);
            return StatusCode(500, new { success = false, message = "Error generating download URL" });
        }
    }

    [HttpDelete("{userId}/{fileName}")]
    public async Task<IActionResult> DeleteProfilePicture(string userId, string fileName)
    {
        try
        {
            _logger.LogInformation("Deleting profile picture for user {UserId}, file {FileName}", userId, fileName);

            var success = await _s3Service.DeleteProfilePictureAsync(userId, fileName);

            if (success)
            {
                return Ok(new { success = true, message = "Profile picture deleted successfully" });
            }
            else
            {
                return StatusCode(500, new { success = false, message = "Failed to delete profile picture" });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting profile picture for user {UserId}, file {FileName}", userId, fileName);
            return StatusCode(500, new { success = false, message = "Error deleting profile picture" });
        }
    }

    [HttpGet("list/{userId}")]
    public async Task<IActionResult> ListProfilePictures(string userId)
    {
        try
        {
            _logger.LogInformation("Listing profile pictures for user {UserId}", userId);

            var fileNames = await _s3Service.ListUserProfilePicturesAsync(userId);

            return Ok(new
            {
                success = true,
                files = fileNames,
                count = fileNames.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing profile pictures for user {UserId}", userId);
            return StatusCode(500, new { success = false, message = "Error listing profile pictures" });
        }
    }

    [HttpGet("current/{userId}")]
    public async Task<IActionResult> GetCurrentProfilePicture(string userId)
    {
        try
        {
            _logger.LogInformation("Getting current profile picture for user {UserId}", userId);

            if (!int.TryParse(userId, out int userIdInt))
            {
                _logger.LogError("Invalid userId format: {UserId}", userId);
                return BadRequest(new { success = false, message = "Invalid user ID format" });
            }

            var profilePictureUrl = await _userService.GetProfilePictureUrlAsync(userIdInt);

            if (string.IsNullOrEmpty(profilePictureUrl))
            {
                return Ok(new
                {
                    success = true,
                    hasProfilePicture = false,
                    profilePictureUrl = (string?)null
                });
            }

            return Ok(new
            {
                success = true,
                hasProfilePicture = true,
                profilePictureUrl = profilePictureUrl
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting current profile picture for user {UserId}", userId);
            return StatusCode(500, new { success = false, message = "Error getting current profile picture" });
        }
    }

    [HttpPost("update-url/{userId}")]
    public async Task<IActionResult> UpdateProfilePictureUrl(string userId, [FromBody] UpdateProfilePictureUrlRequest request)
    {
        try
        {
            _logger.LogInformation("Updating profile picture URL for user {UserId}", userId);

            if (!int.TryParse(userId, out int userIdInt))
            {
                _logger.LogError("Invalid userId format: {UserId}", userId);
                return BadRequest(new { success = false, message = "Invalid user ID format" });
            }

            var success = await _userService.UpdateProfilePictureUrlAsync(userIdInt, request.ProfilePictureUrl);

            if (success)
            {
                return Ok(new { success = true, message = "Profile picture URL updated successfully" });
            }
            else
            {
                return StatusCode(500, new { success = false, message = "Failed to update profile picture URL" });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating profile picture URL for user {UserId}", userId);
            return StatusCode(500, new { success = false, message = "Error updating profile picture URL" });
        }
    }

    private bool IsValidImageFile(string fileName)
    {
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return allowedExtensions.Contains(extension);
    }
}

public class UploadUrlRequest
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public string ContentType { get; set; } = string.Empty;

    [Required]
    public long FileSize { get; set; }
}

