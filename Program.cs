using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using AwsS3StorageApi.Configuration;
using AwsS3StorageApi.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Bind AwsS3Settings from appsettings.json
builder.Services.Configure<AwsS3Settings>(
    builder.Configuration.GetSection(AwsS3Settings.SectionName));

// 2. Configure Multipart Body Length & Kestrel Limits for Large Video Uploads (up to 500 MB)
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 500 * 1024 * 1024; // 500 MB
});

builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.MaxRequestBodySize = 500 * 1024 * 1024; // 500 MB
});

// 3. Register IAmazonS3 Client
builder.Services.AddSingleton<IAmazonS3>(sp =>
{
    var s3Settings = sp.GetRequiredService<IOptions<AwsS3Settings>>().Value;
    var region = RegionEndpoint.GetBySystemName(s3Settings.Region);

    if (!string.IsNullOrWhiteSpace(s3Settings.AccessKey) &&
        !string.IsNullOrWhiteSpace(s3Settings.SecretKey))
    {
        var credentials = new BasicAWSCredentials(s3Settings.AccessKey, s3Settings.SecretKey);
        return new AmazonS3Client(credentials, region);
    }

    // Fallback to default AWS credentials chain (IAM Role, Env Vars, or AWS CLI Profile)
    return new AmazonS3Client(region);
});

// 4. Register Storage Service
builder.Services.AddScoped<IS3StorageService, S3StorageService>();

builder.Services.AddControllers();

// 5. .NET 10 Built-in OpenAPI 3.1 Document Generation (/openapi/v1.json)
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // 2. Swagger UI (/swagger)
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "AwsS3StorageApi v1");
    });

    // 3. Scalar UI (/scalar/v1)
    app.MapScalarApiReference();}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
