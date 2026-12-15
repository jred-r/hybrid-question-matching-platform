using Azure.Core;
using Azure.Identity;
using HQMP.Application;
using HQMP.Infrastructure;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        services.AddSingleton<TokenCredential>(_ =>
        {
            var clientId = context.Configuration["Azure:ManagedIdentityClientId"];
            return string.IsNullOrWhiteSpace(clientId)
                ? new DefaultAzureCredential()
                : new DefaultAzureCredential(new DefaultAzureCredentialOptions { ManagedIdentityClientId = clientId });
        });
        services.AddScoped<IPlatformRepository, DapperPlatformRepository>();
        services.AddScoped<IBlobStorage, AzureBlobStorageAdapter>();
        services.AddScoped<IQuestionNormalizer, QuestionNormalizer>();
        services.AddScoped<ICandidateRetriever, SqliteCandidateRetriever>();
        services.AddScoped<ISemanticScoringProvider, LocalSemanticScoringProvider>();
        services.AddScoped<IMatchingEngine, EnsembleMatchingEngine>();
        services.AddScoped<IQuestionExtractor, PdfQuestionExtractor>();
        services.AddScoped<IQuestionJobProcessor, QuestionJobProcessor>();
    })
    .Build();

host.Run();
