using Hangfire;
using Hangfire.Mongo;
using Hangfire.Mongo.Migration.Strategies.Backup;
using Hangfire.Mongo.Migration.Strategies;
using Langflow.Automation.Application;
using Langflow.Automation.Application.Abstractions;
using Langflow.Automation.Infrastructure;
using LangflowGitLabReview.Api.Configuration;
using LangflowGitLabReview.Api.Infrastructure;
using LangflowGitLabReview.Api.Jobs;
using LangflowGitLabReview.Api.Services;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddSignalR();

builder.Services.Configure<GitLabOptions>(builder.Configuration.GetSection(GitLabOptions.SectionName));
builder.Services.Configure<LangflowOptions>(builder.Configuration.GetSection(LangflowOptions.SectionName));
builder.Services.Configure<PowerAutomateOptions>(builder.Configuration.GetSection(PowerAutomateOptions.SectionName));
builder.Services.Configure<ReviewOptions>(builder.Configuration.GetSection(ReviewOptions.SectionName));
builder.Services.Configure<HangfireOptions>(builder.Configuration.GetSection(HangfireOptions.SectionName));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));

var corsAllowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:3001"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCorsPolicy", policy =>
    {
        policy.WithOrigins(corsAllowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

builder.Services.AddSingleton<ReviewQueue>();
builder.Services.AddSingleton<ConfigurationDiagnostics>();
builder.Services.AddSingleton<ReviewPromptBuilder>();
builder.Services.AddSingleton<ReviewOutputParser>();
builder.Services.AddScoped<ReviewOrchestrator>();
builder.Services.AddHostedService<ReviewProcessingWorker>();
builder.Services.AddScoped<DailyReviewBotJob>();
builder.Services.AddScoped<HangfireJobDispatcher>();
builder.Services.AddScoped<IAutomationJobDispatcher, HangfireJobDispatcher>();

builder.Services.AddAutomationApplication();
builder.Services.AddAutomationInfrastructure(builder.Configuration);

builder.Services.AddDbContext<ReviewAuditDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("AuditDatabase") ?? "Data Source=audits.db"));

builder.Services.AddHangfire((serviceProvider, configuration) =>
{
    var options = serviceProvider.GetRequiredService<IOptionsMonitor<HangfireOptions>>().CurrentValue;

    configuration
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UseMongoStorage(
            options.MongoConnectionString,
            options.MongoDatabase,
            new MongoStorageOptions
            {
                Prefix = "hangfire",
                MigrationOptions = new MongoMigrationOptions
                {
                    MigrationStrategy = new MigrateMongoMigrationStrategy(),
                    BackupStrategy = new CollectionMongoBackupStrategy()
                }
            });
});
builder.Services.AddHangfireServer();

builder.Services.AddHttpClient<GitLabClient>((serviceProvider, client) =>
{
    var gitLabOptions = serviceProvider.GetRequiredService<IOptionsMonitor<GitLabOptions>>().CurrentValue;
    var reviewOptions = serviceProvider.GetRequiredService<IOptionsMonitor<ReviewOptions>>().CurrentValue;

    if (Uri.TryCreate(gitLabOptions.BaseUrl, UriKind.Absolute, out var baseAddress))
    {
        client.BaseAddress = baseAddress;
    }

    client.Timeout = TimeSpan.FromSeconds(reviewOptions.RequestTimeoutSeconds);
}).ConfigurePrimaryHttpMessageHandler(serviceProvider =>
{
    var gitLabOptions = serviceProvider.GetRequiredService<IOptionsMonitor<GitLabOptions>>().CurrentValue;
    return HttpClientFactoryHelpers.CreateHandler(gitLabOptions.VerifySsl);
});

builder.Services.AddHttpClient<LangflowClient>((serviceProvider, client) =>
{
    var langflowOptions = serviceProvider.GetRequiredService<IOptionsMonitor<LangflowOptions>>().CurrentValue;
    var reviewOptions = serviceProvider.GetRequiredService<IOptionsMonitor<ReviewOptions>>().CurrentValue;

    if (Uri.TryCreate(langflowOptions.BaseUrl, UriKind.Absolute, out var baseAddress))
    {
        client.BaseAddress = baseAddress;
    }

    client.Timeout = TimeSpan.FromSeconds(reviewOptions.RequestTimeoutSeconds);
}).ConfigurePrimaryHttpMessageHandler(serviceProvider =>
{
    var langflowOptions = serviceProvider.GetRequiredService<IOptionsMonitor<LangflowOptions>>().CurrentValue;
    return HttpClientFactoryHelpers.CreateHandler(langflowOptions.VerifySsl);
});

builder.Services.AddHttpClient<PowerAutomateClient>((serviceProvider, client) =>
{
    var powerAutomateOptions = serviceProvider.GetRequiredService<IOptionsMonitor<PowerAutomateOptions>>().CurrentValue;
    var reviewOptions = serviceProvider.GetRequiredService<IOptionsMonitor<ReviewOptions>>().CurrentValue;

    client.Timeout = TimeSpan.FromSeconds(reviewOptions.RequestTimeoutSeconds);

    if (Uri.TryCreate(powerAutomateOptions.FlowUrl, UriKind.Absolute, out var baseAddress))
    {
        client.BaseAddress = baseAddress;
    }
}).ConfigurePrimaryHttpMessageHandler(serviceProvider =>
{
    var powerAutomateOptions = serviceProvider.GetRequiredService<IOptionsMonitor<PowerAutomateOptions>>().CurrentValue;
    return HttpClientFactoryHelpers.CreateHandler(powerAutomateOptions.VerifySsl);
});

var app = builder.Build();
var hangfireOptions = app.Services.GetRequiredService<IOptionsMonitor<HangfireOptions>>().CurrentValue;

app.UseExceptionHandler();
app.UseCors("FrontendCorsPolicy");
app.UseStaticFiles();

if (hangfireOptions.Enabled)
{
    app.UseHangfireDashboard("/hangfire", new DashboardOptions
    {
        Authorization = [new AllowAllHangfireDashboardAuthorizationFilter()]
    });

    var recurringOptions = new RecurringJobOptions
    {
        TimeZone = ResolveTimeZone(hangfireOptions.TimeZoneId)
    };

    RecurringJob.AddOrUpdate<DailyReviewBotJob>(
        recurringJobId: "daily-review-bot-maintenance",
        methodCall: job => job.RunAsync(CancellationToken.None),
        cronExpression: hangfireOptions.DailyCron,
        options: recurringOptions);
}

app.MapControllers();
app.MapHub<LangflowGitLabReview.Api.Hubs.AutomationHub>("/hubs/automation");

app.MapGet("/dashboard", async context =>
{
    var dashboardPath = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "dashboard.html");
    if (!File.Exists(dashboardPath))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsync("dashboard.html not found");
        return;
    }

    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(dashboardPath);
});

app.MapGet("/dashboard/flow/{flowId}", (string flowId, IOptionsMonitor<LangflowOptions> options) =>
{
    var baseUrl = ResolveLangflowBrowserUrl(options.CurrentValue.BaseUrl);
    if (string.IsNullOrWhiteSpace(baseUrl))
    {
        return Results.Problem(
            title: "Langflow URL is not configured.",
            detail: "Set Langflow__BaseUrl in your environment.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    return Results.Redirect($"{baseUrl.TrimEnd('/')}/flow/{Uri.EscapeDataString(flowId)}");
});

app.MapGet("/", () => Results.Redirect("/dashboard"));
app.MapHealthChecks("/live");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ReviewAuditDbContext>();
    db.Database.EnsureCreated();
}

app.Run();

static string ResolveLangflowBrowserUrl(string? configuredBaseUrl)
{
    if (string.IsNullOrWhiteSpace(configuredBaseUrl))
    {
        return string.Empty;
    }

    if (!Uri.TryCreate(configuredBaseUrl, UriKind.Absolute, out var uri))
    {
        return configuredBaseUrl;
    }

    if (string.Equals(uri.Host, "langflow", StringComparison.OrdinalIgnoreCase))
    {
        var builder = new UriBuilder(uri)
        {
            Host = "localhost"
        };

        return builder.Uri.ToString().TrimEnd('/');
    }

    return configuredBaseUrl.TrimEnd('/');
}

static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
{
    if (string.IsNullOrWhiteSpace(timeZoneId))
    {
        return TimeZoneInfo.Utc;
    }

    try
    {
        return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    }
    catch
    {
        return TimeZoneInfo.Utc;
    }
}
