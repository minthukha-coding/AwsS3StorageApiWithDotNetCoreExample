using Amazon.S3;
using AwsS3StorageApi.Models;
using AwsS3StorageApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AwsS3StorageApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class StorageController : ControllerBase
{
    private readonly IS3StorageService _storageService;

    public StorageController(IS3StorageService storageService)
    {
        _storageService = storageService;
    }

    [HttpPost("upload/image")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 10 * 1024 * 1024)]
    [ProducesResponseType(typeof(S3UploadResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadImage(IFormFile file, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _storageService.UploadImageAsync(file, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("upload/video")]
    [RequestSizeLimit(500 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 500 * 1024 * 1024)]
    [ProducesResponseType(typeof(S3UploadResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadVideo(IFormFile file, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _storageService.UploadVideoAsync(file, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("upload/file")]
    [RequestSizeLimit(100 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 100 * 1024 * 1024)]
    [ProducesResponseType(typeof(S3UploadResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadFile(IFormFile file, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _storageService.UploadFileAsync(file, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("files")]
    [ProducesResponseType(typeof(IReadOnlyList<S3ObjectMetadataDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFiles([FromQuery] string? prefix = null, CancellationToken cancellationToken = default)
    {
        var files = await _storageService.ListFilesAsync(prefix, cancellationToken);
        return Ok(files);
    }

    [HttpGet("presigned-url")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPresignedUrl([FromQuery] string key, [FromQuery] int? expiryMinutes = null)
    {
        if (string.IsNullOrWhiteSpace(key))
            return BadRequest(new { error = "S3 object key is required." });

        var url = await _storageService.GetPresignedUrlAsync(key, expiryMinutes);
        return Ok(new { key, presignedUrl = url });
    }

    [HttpGet("download")]
    public async Task<IActionResult> DownloadFile([FromQuery] string key, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(key))
            return BadRequest(new { error = "S3 object key is required." });

        try
        {
            var fileData = await _storageService.GetFileStreamAsync(key, cancellationToken);
            return File(fileData.FileStream, fileData.ContentType, fileData.FileName, enableRangeProcessing: true);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return NotFound(new { error = $"File with key '{key}' was not found in S3." });
        }
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteFile([FromQuery] string key, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(key))
            return BadRequest(new { error = "S3 object key is required." });

        await _storageService.DeleteFileAsync(key, cancellationToken);
        return NoContent();
    }
}
