using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using VehicleListener.Services;
using VehicleListener.Models;

namespace VehicleListener.Controllers;

[ApiController]
[Route("api/vehicles")]
public class VehicleController : ControllerBase
{
	private readonly VehicleTrackingService 		_vehicleTrackingService;
	private static readonly List<StreamWriter>	_sseClients = [];
	private static readonly object 							_lock = new();

	public VehicleController(VehicleTrackingService vehicleTrackingService, ILogger<VehicleController> logger)
	{
		_vehicleTrackingService = vehicleTrackingService;
		logger.LogInformation("[STARTUP] VehicleController initialized");
	}

	[HttpGet]
	public IActionResult GetAllVehicles()
	{
		return Ok(_vehicleTrackingService.GetAllVehicles());
	}

	[HttpGet("stream")]
	public async Task StreamVehicles(CancellationToken cancellationToken)
	{
		Response.Headers.Append("Content-Type", "text/event-stream");
		Response.Headers.Append("Cache-Control", "no-cache");
		Response.Headers.Append("Connection", "keep-alive");

		var writer = new StreamWriter(Response.Body, Encoding.UTF8, leaveOpen: true);

		lock (_lock)
		{
			_sseClients.Add(writer);
		}

		try
		{
			// Send initial data
			var vehicles = _vehicleTrackingService.GetAllVehicles();
			var json = JsonSerializer.Serialize(vehicles);
			await writer.WriteAsync($"event: init\ndata: {json}\n\n");
			await writer.FlushAsync();

			// Keep connection alive
			while (!cancellationToken.IsCancellationRequested)
			{
				await Task.Delay(1000, cancellationToken);
			}
		}
		finally
		{
			lock (_lock)
			{
				_sseClients.Remove(writer);
			}
		}
	}

	public static async Task BroadcastUpdate(ICollection<VehiclePosition> vehicles)
	{
		var json = JsonSerializer.Serialize(vehicles);
		var message = $"event: update\ndata: {json}\n\n";

		List<StreamWriter> clientsCopy;
		lock (_lock)
		{
			clientsCopy = [.. _sseClients];
		}

		foreach (var client in clientsCopy)
		{
			try
			{
				await client.WriteAsync(message);
				await client.FlushAsync();
			}
			catch
			{
				lock (_lock)
				{
					_sseClients.Remove(client);
				}
			}
		}
	}
}
