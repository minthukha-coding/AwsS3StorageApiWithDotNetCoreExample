namespace AwsS3StorageApi.Configuration;

public sealed class AwsS3Settings
{
    public const string SectionName = "AwsS3Settings";

    public string BucketName { get; set; } = string.Empty;
    public string Region { get; set; } = "ap-southeast-1";
    public string? AccessKey { get; set; }
    public string? SecretKey { get; set; }
    public int PresignedUrlExpiryMinutes { get; set; } = 60;

    // Default Limits: Image = 10 MB, Video = 500 MB, General File = 100 MB
    public long MaxImageSizeBytes { get; set; } = 10 * 1024 * 1024;
    public long MaxVideoSizeBytes { get; set; } = 500 * 1024 * 1024;
    public long MaxFileSizeBytes { get; set; } = 100 * 1024 * 1024;

    public string[] AllowedImageExtensions { get; set; } = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
    public string[] AllowedVideoExtensions { get; set; } = [".mp4", ".mov", ".webm", ".mkv", ".avi"];
    public string[] AllowedFileExtensions { get; set; } = [".pdf", ".docx", ".xlsx", ".csv", ".txt", ".zip"];
}
