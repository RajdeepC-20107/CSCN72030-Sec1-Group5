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

// Shared domain state and application services (one composed scope per host).
SharedRegistry sharedRegistry = new();
ShowState showState = new();
CommandBus commandBus = CommandBus.Instance;
builder.Services.AddSingleton(sharedRegistry);
builder.Services.AddSingleton(sharedRegistry.Devices);
builder.Services.AddSingleton(sharedRegistry.MotionSenseables);
builder.Services.AddSingleton(showState);
builder.Services.AddSingleton(commandBus);
builder.Services.AddSingleton<DevicePoller>();
builder.Services.AddSingleton<CommandDispatcher>();
builder.Services.AddSingleton<DeviceStateNotifier>();
builder.Services.AddSingleton<InterruptHandler>();
builder.Services.AddSingleton<InterruptNotifier>();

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
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        // Local admin panel: avoid stale JS/CSS after rebuilds.
        ctx.Context.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        ctx.Context.Response.Headers.Pragma = "no-cache";
        ctx.Context.Response.Headers.Expires = "0";
    }
});

app.MapHub<ScadaHub>("/hub");

// Any registry revision change is pushed to SignalR clients, no matter
// whether it came from a command, a manager, or a subscribe/unsubscribe.
DeviceStateNotifier notifier = app.Services.GetRequiredService<DeviceStateNotifier>();
SharedRegistry registry = app.Services.GetRequiredService<SharedRegistry>();
DeviceRegistry deviceRegistry = registry.Devices;
MotionSenseableRegistry motionSenseableRegistry = registry.MotionSenseables;

void PublishState(int version) =>
    _ = notifier.PublishAsync(deviceRegistry, motionSenseableRegistry, version);

deviceRegistry.Changed += (_, version) => PublishState(version);
motionSenseableRegistry.Changed += (_, version) => PublishState(version);

// The interrupt state depends on the device statuses and on the settings, so
// it is re-checked after either one changes and pushed only when it differs.
InterruptNotifier interruptNotifier = app.Services.GetRequiredService<InterruptNotifier>();
InterruptHandler interruptHandler = app.Services.GetRequiredService<InterruptHandler>();
deviceRegistry.Changed += (_, _) => _ = interruptNotifier.PublishIfChangedAsync();
interruptHandler.SettingsChanged += (_, _) => _ = interruptNotifier.PublishIfChangedAsync();

// Data-file devices are polled at a fixed interval owned by the domain.
// Polling is an internal process, not a command: it does not go through the
// CommandBus and is never written to the command log.
DevicePoller devicePoller = app.Services.GetRequiredService<DevicePoller>();

// Safety rule: if 50%+ of data-file devices are unhealthy, stop the show.
// Evaluate after each poll (status updates) and also when show starts, so an
// already-unhealthy room doesn't keep playing until a later poll transition.
void EvaluateDeviceHealth()
{
    if (DeviceHealthMonitor.StopShowIfMajorityUnhealthy(deviceRegistry, showState))
    {
        // Show state is not part of the device snapshot; force a snapshot publish so
        // connected clients refresh and observe the auto-stop promptly.
        deviceRegistry.MarkChanged();
    }
}
devicePoller.Polled += (_, _) => EvaluateDeviceHealth();
showState.Started += (_, _) => EvaluateDeviceHealth();

// The lights follow the show: they dim when it starts and come back when it ends.
// Motion sensors raise them while it plays, through MotionSensorManager.
LightsManager.FollowShow(showState, deviceRegistry);

// Motion behavior is triggered by motion sensors observing senseable objects.
// Manual command path (for demo/admin): if a seat/door command changes state,
// treat it as sensed only when that object is observed by at least one sensor.
void OnCommandExecuted(object? _, CommandExecutedEventArgs e)
{
    if (!e.VersionChanged) return;
    switch (e.Args)
    {
        case SetSeatOccupiedCommandArgs seatArgs:
            foreach (var (seat, _) in seatArgs.SeatOccupancies)
            {
                bool observed = deviceRegistry.GetDevicesOfType<MotionSensor>().Any(s => s.Observed.Contains(seat));
                if (observed) MotionSensorManager.HandleSensed(seat, showState, deviceRegistry, motionSenseableRegistry);
            }
            break;
        case SetEntranceDoorOpenCommandArgs doorArgs:
            foreach (var (door, opened) in doorArgs.DoorStates)
            {
                if (!opened) continue;
                bool observed = deviceRegistry.GetDevicesOfType<MotionSensor>().Any(s => s.Observed.Contains(door));
                if (observed) MotionSensorManager.HandleSensed(door, showState, deviceRegistry, motionSenseableRegistry);
            }
            break;
    }
}
commandBus.CommandExecuted += OnCommandExecuted;
app.Lifetime.ApplicationStopping.Register(() => commandBus.CommandExecuted -= OnCommandExecuted);

bool pollDataFileDevices = app.Configuration.GetValue("Polling:DataFileDevices:Enabled", true);
if (pollDataFileDevices)
{
    devicePoller.Start();
    app.Logger.LogInformation(
        "Polling data-file devices every {IntervalSeconds} s.",
        DevicePoller.DefaultInterval.TotalSeconds
    );
}
else
{
    app.Logger.LogInformation("Data-file device polling is disabled by configuration.");
}

// Every command the bus runs is logged, including ones that changed nothing.
// The device poll is not a command and never reaches this subscription.
// Resolving the singleton subscribes it to the command bus; it
// unsubscribes when the host is disposed, so test hosts and restarts do not
// stack handlers.
app.Services.GetRequiredService<CommandLogSubscription>();

app.MapControllers();

app.Run();

/// <summary>
/// Exposed so integration tests can use WebApplicationFactory&lt;Program&gt;.
/// </summary>
public partial class Program { }
