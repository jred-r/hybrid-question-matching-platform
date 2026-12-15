using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace HQMP.Functions;

public sealed class ProcessingFunction(ILogger<ProcessingFunction> logger)
{
    [Function("ProcessQuestionJob")]
    public void Run([QueueTrigger("hqmp-processing", Connection = "AzureWebJobsStorage")] string message)
    {
        using var document = JsonDocument.Parse(message);
        var root = document.RootElement;
        var jobId = root.GetProperty("JobId").GetGuid();
        var blobPath = root.GetProperty("BlobPath").GetString();
        var correlationId = root.GetProperty("CorrelationId").GetString();

        logger.LogInformation(
            "Processing job {JobId} at {BlobPath} with correlation {CorrelationId}",
            jobId,
            blobPath,
            correlationId);
    }
}
