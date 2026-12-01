using AwsS3StorageApi.Models;
using Microsoft.AspNetCore.Http;

namespace AwsS3StorageApi.Services;

public interface IS3StorageService
{
    Task<S3UploadResultDto> UploadImageAsync(IFormFile file, CancellationToken cancellationToken = default);
    Task<S3UploadResultDto> UploadVideoAsync(IFormFile file, CancellationToken cancellationToken = default);
    Task<S3UploadResultDto> UploadFileAsync(IFormFile file, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<S3ObjectMetadataDto>> ListFilesAsync(string? prefix = null, CancellationToken cancellationToken = default);
    Task<S3DownloadStreamDto> GetFileStreamAsync(string key, CancellationToken cancellationToken = default);
    Task<string> GetPresignedUrlAsync(string key, int? expiryMinutes = null);
    Task<bool> DeleteFileAsync(string key, CancellationToken cancellationToken = default);
}
