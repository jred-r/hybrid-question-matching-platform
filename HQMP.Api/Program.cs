using HQMP.Application;
using HQMP.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=hqmp.db"));
builder.Services.AddScoped<IQuestionNormalizer, QuestionNormalizer>();
builder.Services.AddScoped<ICandidateRetriever, SqliteCandidateRetriever>();
builder.Services.AddScoped<ISemanticScoringProvider, LocalSemanticScoringProvider>();
builder.Services.AddScoped<IMatchingEngine, EnsembleMatchingEngine>();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseSerilogRequestLogging();
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (!await db.Questions.AnyAsync())
    {
        db.Questions.AddRange(
            new HQMP.Domain.Question { Text = "What is the primary purpose of encryption?", NormalizedText = "what is the primary purpose of encryption", Category = "Security" },
            new HQMP.Domain.Question { Text = "How do you identify a phishing email?", NormalizedText = "how do you identify a phishing email", Category = "Security Awareness" },
            new HQMP.Domain.Question { Text = "Which Azure service provides managed relational database hosting?", NormalizedText = "which azure service provides managed relational database hosting", Category = "Cloud" },
            new HQMP.Domain.Question { Text = "What is the difference between authentication and authorization?", NormalizedText = "what is the difference between authentication and authorization", Category = "Identity" },
            new HQMP.Domain.Question { Text = "What should employees do before installing software?", NormalizedText = "what should employees do before installing software", Category = "Compliance" });
        await db.SaveChangesAsync();
    }
}

app.Run();
