using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace UserService.Lambda.Services;

public class S3Service : IS3Service
{
    private readonly IAmazonS3 _s3Client;
    private readonly IConfiguration _configuration;
    private readonly ILogger<S3Service> _logger;
    private readonly string _bucketName;

    public S3Service(IAmazonS3 s3Client, IConfiguration configuration, ILogger<S3Service> logger)
    {
        _s3Client = s3Client;
        _configuration = configuration;
        _logger = logger;
        _bucketName = _configuration["AWS:S3:ProfilePicturesBucket"] ?? "account-management-profile-pictures-dev";
    }

    public Task<string> GeneratePresignedUploadUrlAsync(string userId, string fileName, string contentType)
    {
        try
        {
            var key = $"profile-pictures/{userId}/{fileName}";
            
            var request = new GetPreSignedUrlRequest
            {
                BucketName = _bucketName,
                Key = key,
                Verb = HttpVerb.PUT,
                Expires = DateTime.UtcNow.AddMinutes(15), // 15 minutes to upload
                ContentType = contentType,
                ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256
            };

            var presignedUrl = _s3Client.GetPreSignedURL(request);
            
            _logger.LogInformation("Generated presigned upload URL for user {UserId}, file {FileName}", userId, fileName);
            
            return Task.FromResult(presignedUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating presigned upload URL for user {UserId}, file {FileName}", userId, fileName);
            throw;
        }
    }

    public Task<string> GetPresignedDownloadUrlAsync(string userId, string fileName)
    {
        try
        {
            var key = $"profile-pictures/{userId}/{fileName}";
            
            var request = new GetPreSignedUrlRequest
            {
                BucketName = _bucketName,
                Key = key,
                Verb = HttpVerb.GET,
                Expires = DateTime.UtcNow.AddHours(1) // 1 hour to download
            };

            var presignedUrl = _s3Client.GetPreSignedURL(request);
            
            _logger.LogInformation("Generated presigned download URL for user {UserId}, file {FileName}", userId, fileName);
            
            return Task.FromResult(presignedUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating presigned download URL for user {UserId}, file {FileName}", userId, fileName);
            throw;
        }
    }

    public async Task<bool> DeleteProfilePictureAsync(string userId, string fileName)
    {
        try
        {
            var key = $"profile-pictures/{userId}/{fileName}";
            
            var request = new DeleteObjectRequest
            {
                BucketName = _bucketName,
                Key = key
            };

            await _s3Client.DeleteObjectAsync(request);
            
            _logger.LogInformation("Deleted profile picture for user {UserId}, file {FileName}", userId, fileName);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting profile picture for user {UserId}, file {FileName}", userId, fileName);
            return false;
        }
    }

    public async Task<List<string>> ListUserProfilePicturesAsync(string userId)
    {
        try
        {
            var prefix = $"profile-pictures/{userId}/";
            
            var request = new ListObjectsV2Request
            {
                BucketName = _bucketName,
                Prefix = prefix
            };

            var response = await _s3Client.ListObjectsV2Async(request);
            
            var fileNames = response.S3Objects
                .Select(obj => obj.Key.Replace(prefix, ""))
                .ToList();
            
            _logger.LogInformation("Listed {Count} profile pictures for user {UserId}", fileNames.Count, userId);
            
            return fileNames;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing profile pictures for user {UserId}", userId);
            return new List<string>();
        }
    }
}
