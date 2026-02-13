using System.Net;
using System.Net.Sockets;
using Digitraffic.Link.ETSI.EtsiLibrary;
using Digitraffic.Link.ETSI.EtsiLibrary.Facilities.CAM;
using VehicleListener.Models;

namespace VehicleListener.Services;

public class UdpListenerService(IConfiguration configuration, VehicleTrackingService vehicleTrackingService, ILogger<UdpListenerService> logger) : BackgroundService
{
	private readonly IConfiguration 							_configuration = configuration;
	private readonly VehicleTrackingService 			_vehicleTrackingService = vehicleTrackingService;
	private readonly ILogger<UdpListenerService>	_logger = logger;
	private UdpClient? 														_udpClient;
	private readonly string 											_license = "";

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		var host = _configuration["Udp:Host"] ?? "0.0.0.0";
		var port = _configuration.GetValue<int>("Udp:Port", 14444);

		_logger.LogInformation("[STARTUP] UdpListenerService starting...");
		_logger.LogInformation("[STARTUP] Attempting to bind UDP socket to port: {Port}", port);

		try
		{
			LibInitializer.Initialize(_license);
			var endpoint = new IPEndPoint(IPAddress.Parse(host), port);
			_udpClient = new UdpClient(endpoint);

			_logger.LogInformation("[STARTUP] UDP listener successfully bound to {Host}:{Port}", host, port);
			_logger.LogInformation("[STARTUP] UdpListenerService initialization COMPLETED");

			while (!stoppingToken.IsCancellationRequested)
			{
				try
				{
					var result = await _udpClient.ReceiveAsync(stoppingToken);
					ProcessUdpMessage(result.Buffer);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Error receiving UDP message");
				}
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "[STARTUP] Failed to start UDP listener on port {Port}", port);
			throw new InvalidOperationException($"Failed to start UDP listener on port {port}", ex);
		}
	}

	private void ProcessUdpMessage(byte[] data)
	{
		if (data.Length < 50) return;

		try
		{
			IETSIMessage message = ETSIFactory.DecodeByteArray(data);

      if (message.Payload is not CAM cam)
      {
        _logger.LogWarning("Received non-CAM message, ignoring");
        return;
      }

      uint? stationId = cam.Header.StationID;
			double? latitude = cam.Cam.Parameters.BasicContainer.ReferencePosition.Latitude / 10000000.0;
			double? longitude = cam.Cam.Parameters.BasicContainer.ReferencePosition.Longitude / 10000000.0;
			double? heading = cam.Cam.Parameters.HighFrequencyContainer.BasicVehicleContainerHighFrequency.Heading.Value / 10.0;
			double? speed = cam.Cam.Parameters.HighFrequencyContainer.BasicVehicleContainerHighFrequency.Speed.SpeedValue * 0.036;

			string? stationType = null;
			if(cam.Cam.Parameters.BasicContainer.StationType != null)
			{
				stationType = cam.Cam.Parameters.BasicContainer.StationType.ToString();
			}

			 

			var position = new VehiclePosition(stationId, latitude, longitude, speed, heading, stationType);
			_vehicleTrackingService.UpdateVehicle(position);
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Failed to parse UDP message");
		}
	}

	public override void Dispose()
	{
		_udpClient?.Dispose();
		base.Dispose();
	}
}
