using System.Collections.Concurrent;
using VehicleListener.Models;

namespace VehicleListener.Services;

public class VehicleTrackingService
{
	private readonly ConcurrentDictionary<long, VehiclePosition>	_vehicles = new();
	private const long 																						StaleThresholdMs = 1000; // 1 second
	private readonly ILogger<VehicleTrackingService> 							_logger;

	public VehicleTrackingService(ILogger<VehicleTrackingService> logger)
	{
		_logger = logger;
		_logger.LogInformation("[STARTUP] VehicleTrackingService initialized - ready to track vehicles");
	}

	public void UpdateVehicle(VehiclePosition position)
	{
		if(position.StationId != null)
		{

			bool isNew = !_vehicles.ContainsKey((long) position.StationId);
			_vehicles[(long) position.StationId] = position;

			if (isNew)
			{
				_logger.LogInformation("[VEHICLE] New vehicle tracked - Station ID: {StationId}, Position: ({Lat}, {Lon}), Speed: {Speed} km/h | Total: {Total}", position.StationId, position.Latitude, position.Longitude, position.Speed, _vehicles.Count);
			}
		}
	}

	public ICollection<VehiclePosition> GetAllVehicles()
	{
		RemoveStaleVehicles();
		return _vehicles.Values;
	}

	public VehiclePosition? GetVehicle(long stationId)
	{
		return _vehicles.TryGetValue(stationId, out var vehicle) ? vehicle : null;
	}

	private void RemoveStaleVehicles()
	{
		long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		int initialCount = _vehicles.Count;

		var staleKeys = _vehicles
				.Where(kvp => now - kvp.Value.LastUpdate > StaleThresholdMs)
				.Select(kvp => kvp.Key)
				.ToList();

		foreach (var key in staleKeys)
		{
			_vehicles.TryRemove(key, out _);
		}

		int removedCount = initialCount - _vehicles.Count;
		if (removedCount > 0)
		{
			_logger.LogInformation(
					"[VEHICLE] Cleanup: Removed {RemovedCount} stale vehicle(s), {ActiveCount} active vehicle(s) remaining",
					removedCount, _vehicles.Count);
		}
	}

	public int GetVehicleCount()
	{
		RemoveStaleVehicles();
		return _vehicles.Count;
	}
}
