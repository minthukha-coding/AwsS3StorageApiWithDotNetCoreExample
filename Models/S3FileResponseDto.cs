namespace AwsS3StorageApi.Models;

public sealed record S3UploadResultDto(
    string Key,
    string FileName,
    string Category,
    string ContentType,
    long SizeBytes,
    string PresignedUrl,
    DateTime UploadedAtUtc
);

public sealed record S3ObjectMetadataDto(
    string Key,
    string FileName,
    long SizeBytes,
    DateTime? LastModifiedUtc,
    string ETag,
    string PresignedUrl
);

public sealed record S3DownloadStreamDto(
    Stream FileStream,
    string ContentType,
    string FileName,
    long ContentLength
);
