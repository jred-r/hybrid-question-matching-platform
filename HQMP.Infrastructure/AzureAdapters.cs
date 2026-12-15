using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using HQMP.Application;
using Microsoft.Extensions.Configuration;
using Azure.Storage.Blobs.Models;
using System.Text;
using System.Text.Json;

namespace HQMP.Infrastructure;

public sealed class AzureBlobStorageAdapter(IConfiguration configuration) : IBlobStorage
{
    public async Task<string> UploadAsync(Stream content, string blobPath, string contentType, CancellationToken cancellationToken)
    {
        var connection = configuration["Azure:StorageConnection"];
        if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Azure:StorageConnection is not configured.");
        var containerName = configuration["Azure:BlobContainer"] ?? "hqmp";
        var container = new BlobContainerClient(connection, containerName);
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await container.GetBlobClient(blobPath).UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, cancellationToken);
        return blobPath;
    }

    public async Task<Stream?> DownloadAsync(string blobPath, CancellationToken cancellationToken)
    {
        var connection = configuration["Azure:StorageConnection"];
        if (string.IsNullOrWhiteSpace(connection)) return null;
        var containerName = configuration["Azure:BlobContainer"] ?? "hqmp";
        var container = new BlobContainerClient(connection, containerName);
        var response = await container.GetBlobClient(blobPath).DownloadStreamingAsync(cancellationToken: cancellationToken);
        return response.Value.Content;
    }
}

public sealed class AzureProcessingQueueAdapter(IConfiguration configuration) : IProcessingQueue
{
    public async Task PublishAsync(Guid jobId, string blobPath, string correlationId, CancellationToken cancellationToken)
    {
        var connection = configuration["Azure:StorageConnection"];
        if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Azure:StorageConnection is not configured.");
        var queueName = configuration["Azure:QueueName"] ?? "hqmp-processing";
        var queue = new QueueClient(connection, queueName);
        await queue.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        var payload = JsonSerializer.Serialize(new { JobId = jobId, BlobPath = blobPath, SubmittedAt = DateTimeOffset.UtcNow, CorrelationId = correlationId });
        await queue.SendMessageAsync(Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)), cancellationToken);
    }
}

public sealed class LocalBlobStorageAdapter(IConfiguration configuration) : IBlobStorage
{
    public async Task<string> UploadAsync(Stream content, string blobPath, string contentType, CancellationToken cancellationToken)
    {
        var root = configuration["Storage:LocalRoot"] ?? "storage";
        var fullPath = Path.Combine(root, blobPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using var destination = File.Create(fullPath);
        await content.CopyToAsync(destination, cancellationToken);
        return blobPath;
    }

    public Task<Stream?> DownloadAsync(string blobPath, CancellationToken cancellationToken)
    {
        var root = configuration["Storage:LocalRoot"] ?? "storage";
        var fullPath = Path.Combine(root, blobPath);
        return Task.FromResult<Stream?>(File.Exists(fullPath) ? File.OpenRead(fullPath) : null);
    }
}

public sealed class LocalProcessingQueueAdapter : IProcessingQueue
{
    public Task PublishAsync(Guid jobId, string blobPath, string correlationId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
