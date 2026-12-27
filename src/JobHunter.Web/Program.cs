using JobHunter.Application.Interfaces;
using JobHunter.Application.Services;
using JobHunter.Infrastructure.AI;
using JobHunter.Infrastructure.Collectors;
using JobHunter.Infrastructure.Persistence;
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

// Register HttpClient for Collectors
builder.Services.AddHttpClient<ArbeitnowCollector>();
builder.Services.AddHttpClient<RemotiveCollector>();

// Register AI Matcher & Options
builder.Services.Configure<GeminiOptions>(options =>
{
    options.ApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;
});
builder.Services.AddHttpClient<IJobMatcher, GeminiJobMatcher>();

// Register Collectors
builder.Services.AddScoped<IJobCollector, ArbeitnowCollector>();
builder.Services.AddScoped<IJobCollector, RemotiveCollector>();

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
