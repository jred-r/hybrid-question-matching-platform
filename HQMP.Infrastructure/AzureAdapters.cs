using Azure.Core;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using HQMP.Application;
using Microsoft.Extensions.Configuration;
using Azure.Storage.Blobs.Models;
using System.Text;
using System.Text.Json;

namespace HQMP.Infrastructure;

public sealed class AzureBlobStorageAdapter(IConfiguration configuration, TokenCredential credential) : IBlobStorage
{
    public async Task<string> UploadAsync(Stream content, string blobPath, string contentType, CancellationToken cancellationToken)
    {
        var serviceUri = configuration["Azure:BlobServiceUri"];
        if (!Uri.TryCreate(serviceUri, UriKind.Absolute, out var uri))
            throw new InvalidOperationException("Azure:BlobServiceUri must be configured when Azure storage is enabled.");
        var containerName = configuration["Azure:BlobContainer"] ?? "hqmp";
        var container = new BlobServiceClient(uri, credential).GetBlobContainerClient(containerName);
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await container.GetBlobClient(blobPath).UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, cancellationToken);
        return blobPath;
    }

    public async Task<Stream?> DownloadAsync(string blobPath, CancellationToken cancellationToken)
    {
        var serviceUri = configuration["Azure:BlobServiceUri"];
        if (!Uri.TryCreate(serviceUri, UriKind.Absolute, out var uri))
            throw new InvalidOperationException("Azure:BlobServiceUri must be configured when Azure storage is enabled.");
        var containerName = configuration["Azure:BlobContainer"] ?? "hqmp";
        var container = new BlobServiceClient(uri, credential).GetBlobContainerClient(containerName);
        var response = await container.GetBlobClient(blobPath).DownloadStreamingAsync(cancellationToken: cancellationToken);
        return response.Value.Content;
    }
}

public sealed class AzureProcessingQueueAdapter(IConfiguration configuration, TokenCredential credential) : IProcessingQueue
{
    public async Task PublishAsync(Guid jobId, string blobPath, string correlationId, CancellationToken cancellationToken)
    {
        var serviceUri = configuration["Azure:QueueServiceUri"];
        if (!Uri.TryCreate(serviceUri, UriKind.Absolute, out var uri))
            throw new InvalidOperationException("Azure:QueueServiceUri must be configured when Azure storage is enabled.");
        var queueName = configuration["Azure:QueueName"] ?? "hqmp-processing";
        var queue = new QueueServiceClient(uri, credential).GetQueueClient(queueName);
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
