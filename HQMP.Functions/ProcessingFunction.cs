using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using HQMP.Application;
using System.Text.Json;

namespace HQMP.Functions;

public sealed class ProcessingFunction(
    IQuestionJobProcessor jobProcessor,
    ILogger<ProcessingFunction> logger)
{
    [Function("ProcessQuestionJob")]
    public async Task Run(
        [QueueTrigger("hqmp-processing", Connection = "AzureWebJobsStorage")] string message,
        FunctionContext context)
    {
        using var document = JsonDocument.Parse(message);
        if (!document.RootElement.TryGetProperty("JobId", out var jobIdValue) ||
            !jobIdValue.TryGetGuid(out var jobId))
            throw new JsonException("Queue message does not contain a valid JobId.");

        logger.LogInformation("Processing matching job {JobId}", jobId);
        await jobProcessor.ProcessAsync(jobId, context.CancellationToken);
    }
}
