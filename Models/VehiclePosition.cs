namespace VehicleListener.Models;

public class VehiclePosition(long? stationId, double? latitude, double? longitude, double? speed, double? heading, string? stationType)
{
	public long? StationId { get; set; } = stationId;
	public double? Latitude { get; set; } = latitude;
	public double? Longitude { get; set; } = longitude;
	public double? Speed { get; set; } = speed;
	public double? Heading { get; set; } = heading;
	public string? StationType { get; set; } = stationType;
	public long? LastUpdate { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
