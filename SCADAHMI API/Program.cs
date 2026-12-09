using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using SCADAHMI_API.Data;
using SCADAHMI_API.Hubs;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

var builder = WebApplication.CreateBuilder(args);

// JSON serialization is shared by MVC controllers and minimal endpoints so
// both produce the same wire shape. ConfigureHttpJsonOptions alone does not
// affect controllers.
static void ConfigureJson(JsonSerializerOptions options)
{
    options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.Converters.Add(new JsonStringEnumConverter());
}

// API Controllers
builder.Services.AddControllers()
    .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions));
builder.Services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

// SignalR
builder.Services.AddSignalR();

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SCADA HMI API",
        Version = "v1"
    });
});

// SQLite database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=absolute-cinema.db"
    )
);

// Local clients (browser, Android, CLI) need CORS during development.
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("LocalClients", policy =>
            policy.SetIsOriginAllowed(_ => true)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials());
    });
}

// Shared domain state and application services
builder.Services.AddSingleton<DeviceRegistry>();
builder.Services.AddSingleton<DevicePoller>();
builder.Services.AddSingleton<CommandDispatcher>();
builder.Services.AddSingleton(sp => new LightingAutomation(sp.GetRequiredService<DeviceRegistry>()));
builder.Services.AddSingleton<DeviceStateNotifier>();

// Event logging
builder.Services.AddSingleton<EventLogQueue>();
builder.Services.AddSingleton<EventLogService>();
builder.Services.AddSingleton<CommandLogSubscription>();
builder.Services.AddHostedService<EventLogWorker>();

builder.WebHost.UseUrls("http://0.0.0.0:5207");

var app = builder.Build();

// Create the SQLite file and apply any pending migrations before serving requests.
using (IServiceScope scope = app.Services.CreateScope())
{
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Swagger UI
if (app.Environment.IsDevelopment())
{
    app.UseCors("LocalClients");
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "SCADA HMI API v1");
        options.RoutePrefix = "swagger";
    });
}

// Plain HTTP is fine for a local class project; keep redirect in production.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Serve the local test client from wwwroot.
app.UseDefaultFiles();   // maps "/" to "/index.html"
app.UseStaticFiles();

app.MapHub<ScadaHub>("/hub");

// Any registry revision change is pushed to SignalR clients, no matter
// whether it came from a command, a manager, or a subscribe/unsubscribe.
DeviceStateNotifier notifier = app.Services.GetRequiredService<DeviceStateNotifier>();
DeviceRegistry deviceRegistry = app.Services.GetRequiredService<DeviceRegistry>();
deviceRegistry.Changed += (_, version) => _ = notifier.PublishAsync(deviceRegistry, version);

// Data-file devices are polled at a fixed interval owned by the domain.
// Polling is an internal process, not a command: it does not go through the
// CommandBus and is never written to the command log.
DevicePoller devicePoller = app.Services.GetRequiredService<DevicePoller>();
// The automatic lights look at the seat sensor after every poll.
LightingAutomation lightingAutomation = app.Services.GetRequiredService<LightingAutomation>();
devicePoller.Polled += (_, _) => lightingAutomation.Observe();

// API tests turn the loop off so snapshots, versions and sampled values are
// deterministic. Domain tests cover polling; an API test that needs a sample
// calls DevicePoller.PollOnce itself.
if (builder.Configuration.GetValue("DevicePoller:Enabled", true))
{
    devicePoller.Start();
    app.Logger.LogInformation(
        "Polling data-file devices every {IntervalSeconds} s.",
        DevicePoller.DefaultInterval.TotalSeconds
    );
}

// Every command the bus runs is logged, including ones that changed nothing.
// The device poll is not a command and never reaches this subscription.
// Resolving the singleton subscribes it to CommandBus.CommandExecuted; it
// unsubscribes when the host is disposed, so test hosts and restarts do not
// stack handlers.
app.Services.GetRequiredService<CommandLogSubscription>();

app.MapControllers();

app.Run();

/// <summary>
/// Exposed so integration tests can use WebApplicationFactory&lt;Program&gt;.
/// </summary>
public partial class Program { }
