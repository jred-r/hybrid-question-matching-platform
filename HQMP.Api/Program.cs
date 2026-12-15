using HQMP.Application;
using HQMP.Infrastructure;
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
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("Admin", policy => policy.RequireAssertion(_ => true));
    });
}

builder.Services.AddScoped<IPlatformRepository, DapperPlatformRepository>();
builder.Services.AddScoped<IQuestionNormalizer, QuestionNormalizer>();
builder.Services.AddScoped<ICandidateRetriever, SqliteCandidateRetriever>();
builder.Services.AddScoped<ISemanticScoringProvider, LocalSemanticScoringProvider>();
builder.Services.AddScoped<IMatchingEngine, EnsembleMatchingEngine>();
builder.Services.AddScoped<IQuestionExtractor, PdfQuestionExtractor>();
builder.Services.AddHttpClient<HttpPineconeRetriever>();
builder.Services.AddScoped<IPineconeRetriever, HttpPineconeRetriever>();
builder.Services.AddScoped<IJudgeProvider, MockJudgeProvider>();
if (string.IsNullOrWhiteSpace(builder.Configuration["Azure:StorageConnection"]))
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
    var repository = scope.ServiceProvider.GetRequiredService<IPlatformRepository>();
    await repository.EnsureSchemaAsync(CancellationToken.None);
    if (await repository.CountQuestionsAsync(CancellationToken.None) == 0)
    {
        foreach (var question in new[]
        {
            new HQMP.Domain.Question { Text = "What is the primary purpose of encryption?", NormalizedText = "what is the primary purpose of encryption", Category = "Security" },
            new HQMP.Domain.Question { Text = "How do you identify a phishing email?", NormalizedText = "how do you identify a phishing email", Category = "Security Awareness" },
            new HQMP.Domain.Question { Text = "Which Azure service provides managed relational database hosting?", NormalizedText = "which azure service provides managed relational database hosting", Category = "Cloud" },
            new HQMP.Domain.Question { Text = "What is the difference between authentication and authorization?", NormalizedText = "what is the difference between authentication and authorization", Category = "Identity" },
            new HQMP.Domain.Question { Text = "What should employees do before installing software?", NormalizedText = "what should employees do before installing software", Category = "Compliance" }
        })
            await repository.CreateQuestionAsync(question, CancellationToken.None);
    }
}

app.Run();
