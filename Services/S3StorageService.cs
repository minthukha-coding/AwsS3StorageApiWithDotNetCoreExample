using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using AwsS3StorageApi.Configuration;
using AwsS3StorageApi.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace AwsS3StorageApi.Services;

public sealed class S3StorageService : IS3StorageService
{
    private readonly IAmazonS3 _s3Client;
    private readonly AwsS3Settings _settings;
    private readonly ILogger<S3StorageService> _logger;

    public S3StorageService(
        IAmazonS3 s3Client,
        IOptions<AwsS3Settings> settings,
        ILogger<S3StorageService> logger)
    {
        _s3Client = s3Client;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<S3UploadResultDto> UploadImageAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        ValidateFile(file, _settings.MaxImageSizeBytes, _settings.AllowedImageExtensions, "Image");
        return await UploadInternalAsync(file, "images", useMultipartTransfer: false, cancellationToken);
    }

    public async Task<S3UploadResultDto> UploadVideoAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        ValidateFile(file, _settings.MaxVideoSizeBytes, _settings.AllowedVideoExtensions, "Video");
        return await UploadInternalAsync(file, "videos", useMultipartTransfer: true, cancellationToken);
    }

    public async Task<S3UploadResultDto> UploadFileAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        ValidateFile(file, _settings.MaxFileSizeBytes, _settings.AllowedFileExtensions, "Document/File");
        bool useMultipart = file.Length > 15 * 1024 * 1024;
        return await UploadInternalAsync(file, "files", useMultipart, cancellationToken);
    }

    public async Task<IReadOnlyList<S3ObjectMetadataDto>> ListFilesAsync(
        string? prefix = null,
        CancellationToken cancellationToken = default)
    {
        var results = new List<S3ObjectMetadataDto>();
        var request = new ListObjectsV2Request
        {
            BucketName = _settings.BucketName,
            Prefix = string.IsNullOrWhiteSpace(prefix) ? null : prefix.Trim()
        };

        ListObjectsV2Response response;
        do
        {
            response = await _s3Client.ListObjectsV2Async(request, cancellationToken);
            if (response.S3Objects is not null)
            {
                foreach (var obj in response.S3Objects)
                {
                    if (obj.Key.EndsWith('/'))
                        continue;

                    var presignedUrl = await GetPresignedUrlAsync(obj.Key);
                    results.Add(new S3ObjectMetadataDto(
                        Key: obj.Key,
                        FileName: Path.GetFileName(obj.Key),
                        SizeBytes: obj.Size ?? 0L,
                        LastModifiedUtc: obj.LastModified?.ToUniversalTime(),
                        ETag: obj.ETag?.Trim('"') ?? string.Empty,
                        PresignedUrl: presignedUrl
                    ));
                }
            }

            request.ContinuationToken = response.NextContinuationToken;
        } while (response.IsTruncated == true);

        return results;
    }

    public async Task<S3DownloadStreamDto> GetFileStreamAsync(string key, CancellationToken cancellationToken = default)
    {
        var request = new GetObjectRequest
        {
            BucketName = _settings.BucketName,
            Key = key
        };

        var response = await _s3Client.GetObjectAsync(request, cancellationToken);
        var originalFileName = response.Metadata["x-amz-meta-original-filename"]
                               ?? Path.GetFileName(key);

        return new S3DownloadStreamDto(
            FileStream: response.ResponseStream,
            ContentType: response.Headers.ContentType ?? "application/octet-stream",
            FileName: originalFileName,
            ContentLength: response.ContentLength
        );
    }

    public Task<string> GetPresignedUrlAsync(string key, int? expiryMinutes = null)
    {
        var expiry = expiryMinutes ?? _settings.PresignedUrlExpiryMinutes;
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _settings.BucketName,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(expiry)
        };

        string url = _s3Client.GetPreSignedURL(request);
        return Task.FromResult(url);
    }

    public async Task<bool> DeleteFileAsync(string key, CancellationToken cancellationToken = default)
    {
        var deleteRequest = new DeleteObjectRequest
        {
            BucketName = _settings.BucketName,
            Key = key
        };

        await _s3Client.DeleteObjectAsync(deleteRequest, cancellationToken);
        _logger.LogInformation("Deleted S3 object with key: {Key}", key);
        return true;
    }

    private async Task<S3UploadResultDto> UploadInternalAsync(
        IFormFile file,
        string folderPrefix,
        bool useMultipartTransfer,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var sanitizedFileName = Path.GetFileNameWithoutExtension(file.FileName)
            .Replace(" ", "_")
            .ToLowerInvariant();
        var uniqueKey = $"{folderPrefix}/{DateTime.UtcNow:yyyy/MM/dd}/{Guid.NewGuid():N}_{sanitizedFileName}{extension}";
        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
            ? "application/octet-stream"
            : file.ContentType;

        await using var stream = file.OpenReadStream();

        if (useMultipartTransfer)
        {
            var transferConfig = new TransferUtilityConfig
            {
                ConcurrentServiceRequests = 5,
                MinSizeBeforePartUpload = 10 * 1024 * 1024
            };

            using var transferUtility = new TransferUtility(_s3Client, transferConfig);
            var uploadRequest = new TransferUtilityUploadRequest
            {
                InputStream = stream,
                BucketName = _settings.BucketName,
                Key = uniqueKey,
                ContentType = contentType,
                PartSize = 10 * 1024 * 1024
            };
            uploadRequest.Metadata.Add("original-filename", file.FileName);

            await transferUtility.UploadAsync(uploadRequest, cancellationToken);
        }
        else
        {
            var putRequest = new PutObjectRequest
            {
                BucketName = _settings.BucketName,
                Key = uniqueKey,
                InputStream = stream,
                ContentType = contentType,
                AutoCloseStream = false
            };
            putRequest.Metadata.Add("original-filename", file.FileName);

            await _s3Client.PutObjectAsync(putRequest, cancellationToken);
        }

        _logger.LogInformation("Uploaded {Category} to S3 with Key: {Key}", folderPrefix, uniqueKey);

        var presignedUrl = await GetPresignedUrlAsync(uniqueKey);

        return new S3UploadResultDto(
            Key: uniqueKey,
            FileName: file.FileName,
            Category: folderPrefix,
            ContentType: contentType,
            SizeBytes: file.Length,
            PresignedUrl: presignedUrl,
            UploadedAtUtc: DateTime.UtcNow
        );
    }

    private static void ValidateFile(
        IFormFile? file,
        long maxSizeBytes,
        string[] allowedExtensions,
        string categoryName)
    {
        if (file is null || file.Length == 0)
            throw new ArgumentException($"{categoryName} file is empty or missing.");

        if (file.Length > maxSizeBytes)
        {
            var maxMb = maxSizeBytes / (1024 * 1024);
            throw new ArgumentException($"{categoryName} exceeds maximum allowed size of {maxMb} MB.");
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !allowedExtensions.Contains(ext))
        {
            throw new ArgumentException(
                $"Invalid {categoryName} extension '{ext}'. Allowed: {string.Join(", ", allowedExtensions)}");
        }
    }
}
