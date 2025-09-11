using Amazon.S3.Model;

namespace UserService.Lambda.Services;

public interface IS3Service
{
    Task<string> GeneratePresignedUploadUrlAsync(string userId, string fileName, string contentType);
    Task<string> GetPresignedDownloadUrlAsync(string userId, string fileName);
    Task<bool> DeleteProfilePictureAsync(string userId, string fileName);
    Task<List<string>> ListUserProfilePicturesAsync(string userId);
}

