using HQMP.Application;
using HQMP.Api.Middleware;
using HQMP.Infrastructure;
using Azure.Core;
using Azure.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Identity.Web;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Serilog;
using System.Threading.RateLimiting;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
if (!string.IsNullOrWhiteSpace(builder.Configuration["ApplicationInsights:ConnectionString"]))
    builder.Services.AddApplicationInsightsTelemetry();
builder.Services.AddHealthChecks();

var tenantId = builder.Configuration["AzureAd:TenantId"];
var clientId = builder.Configuration["AzureAd:ClientId"];
if (!string.IsNullOrWhiteSpace(tenantId) && !string.IsNullOrWhiteSpace(clientId))
{
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));
    var adminGroupId = builder.Configuration["Authorization:AdminGroupId"];
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("Admin", policy =>
        {
            policy.RequireAuthenticatedUser();
            if (!string.IsNullOrWhiteSpace(adminGroupId))
                policy.RequireClaim("groups", adminGroupId);
            else
                policy.RequireRole("Admin");
        });
    });
}
else
{
    builder.Services.AddAuthentication("Unconfigured")
        .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, UnconfiguredAuthenticationHandler>("Unconfigured", _ => { });
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("Admin", policy => policy.RequireAuthenticatedUser());
    });
}

builder.Services.AddScoped<IPlatformRepository, DapperPlatformRepository>();
builder.Services.AddScoped<IPlatformInitializer, PlatformInitializer>();
builder.Services.AddSingleton<TokenCredential>(_ =>
{
    var clientId = builder.Configuration["Azure:ManagedIdentityClientId"];
    return string.IsNullOrWhiteSpace(clientId)
        ? new DefaultAzureCredential()
        : new DefaultAzureCredential(new DefaultAzureCredentialOptions { ManagedIdentityClientId = clientId });
});
builder.Services.AddScoped<IQuestionNormalizer, QuestionNormalizer>();
builder.Services.AddScoped<ICandidateRetriever, SqliteCandidateRetriever>();
builder.Services.AddScoped<ISemanticScoringProvider, LocalSemanticScoringProvider>();
builder.Services.AddScoped<IMatchingEngine, EnsembleMatchingEngine>();
builder.Services.AddScoped<IQuestionExtractor, PdfQuestionExtractor>();
builder.Services.AddHttpClient<HttpPineconeRetriever>();
builder.Services.AddScoped<IPineconeRetriever, HttpPineconeRetriever>();
builder.Services.AddScoped<IJudgeProvider, MockJudgeProvider>();
var blobServiceUri = builder.Configuration["Azure:BlobServiceUri"];
var queueServiceUri = builder.Configuration["Azure:QueueServiceUri"];
if (string.IsNullOrWhiteSpace(blobServiceUri) != string.IsNullOrWhiteSpace(queueServiceUri))
    throw new InvalidOperationException("Configure both Azure Blob and Queue service URIs, or neither.");
if (string.IsNullOrWhiteSpace(blobServiceUri))
{
    builder.Services.AddScoped<IBlobStorage, LocalBlobStorageAdapter>();
    builder.Services.AddScoped<IProcessingQueue, LocalProcessingQueueAdapter>();
}
else
{
    builder.Services.AddScoped<IBlobStorage, AzureBlobStorageAdapter>();
    builder.Services.AddScoped<IProcessingQueue, AzureProcessingQueueAdapter>();
}
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"];
    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
}));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("api", limiter =>
    {
        limiter.PermitLimit = 120;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});

var app = builder.Build();
app.UseSerilogRequestLogging();
app.UseCors();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    context.Items["CorrelationId"] = correlationId;
    await next();
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
    app.MapOpenApi();
app.MapHealthChecks("/api/v1/health").DisableRateLimiting();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<IPlatformInitializer>();
    var ensureSchema = builder.Configuration.GetValue("Database:InitializeSchema", app.Environment.IsDevelopment());
    var seedDemoData = app.Environment.IsDevelopment() &&
        builder.Configuration.GetValue("Database:SeedDemoData", true);
    await initializer.InitializeAsync(ensureSchema, seedDemoData, CancellationToken.None);
}

app.Run();
