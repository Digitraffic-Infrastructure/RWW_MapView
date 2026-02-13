using VehicleListener.Controllers;
using VehicleListener.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddSingleton<VehicleTrackingService>();
builder.Services.AddHostedService<UdpListenerService>();

var app = builder.Build();

// Serve static files
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

// Background task to broadcast SSE updates every 100ms
_ = Task.Run(async () =>
{
	var vehicleService = app.Services.GetRequiredService<VehicleTrackingService>();

	while (true)
	{
		await Task.Delay(100);
		var vehicles = vehicleService.GetAllVehicles();
		await VehicleController.BroadcastUpdate(vehicles);
	}
});

Console.WriteLine("[STARTUP] Application starting...");
await app.RunAsync();
Console.WriteLine("[STARTUP] Application stopped");
