using JobHunter.Application.Interfaces;
using JobHunter.Application.Services;
using JobHunter.Infrastructure.AI;
using JobHunter.Infrastructure.Collectors;
using JobHunter.Infrastructure.Persistence;
using JobHunter.Infrastructure.Services;
using JobHunter.Web.Components;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// MudBlazor services
builder.Services.AddMudServices();

// Configuration & Connection String
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=jobhunter.db";

// Initialize Database
var dbInitializer = new DbInitializer(connectionString);
dbInitializer.Initialize();

// Register Repositories
builder.Services.AddScoped<IJobRepository>(_ => new JobRepository(connectionString));
builder.Services.AddScoped<IProfileRepository>(_ => new ProfileRepository(connectionString));
builder.Services.AddScoped<ISearchRunRepository>(_ => new SearchRunRepository(connectionString));
builder.Services.AddScoped<IUkSponsorRepository>(_ => new UkSponsorRepository(connectionString));

// Register HttpClient for Collectors & Sync Service
builder.Services.AddHttpClient<ArbeitnowCollector>();
builder.Services.AddHttpClient<RemotiveCollector>();
builder.Services.AddHttpClient<JobicyJobCollector>();
builder.Services.AddHttpClient<RemoteOkJobCollector>();
builder.Services.AddHttpClient<HimalayasJobCollector>();
builder.Services.AddHttpClient<UkSponsorSyncService>();

// Register AI Matcher & Options
builder.Services.Configure<GeminiOptions>(options =>
{
    options.ApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;
});
builder.Services.AddHttpClient<IJobMatcher, GeminiJobMatcher>();
builder.Services.AddHttpClient<ICvAnalyzerService, GeminiCvAnalyzerService>();

// Register PDF Parser Service
builder.Services.AddTransient<IPdfParserService, PdfParserService>();
builder.Services.AddHttpClient<ILikedinPostParserService, LinkedinPostParserService>();

// Register Collectors
builder.Services.AddScoped<IJobCollector, ArbeitnowCollector>();
builder.Services.AddScoped<IJobCollector, RemotiveCollector>();
builder.Services.AddScoped<IJobCollector, JobicyJobCollector>();
builder.Services.AddScoped<IJobCollector, RemoteOkJobCollector>();
builder.Services.AddScoped<IJobCollector, HimalayasJobCollector>();

// Register Factory & Services
builder.Services.AddScoped<IJobCollectorFactory, JobCollectorFactory>();
builder.Services.AddScoped<JobDiscoveryService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
