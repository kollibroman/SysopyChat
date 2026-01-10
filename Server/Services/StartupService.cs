using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Connections;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Server.Helpers;
using Shared.Settings;

namespace Server.Services;

public class StartupService : IHostedService
{
    private readonly ILogger<StartupService> _logger;
    private readonly IOptions<ServerSettings> _serverSettings;
    private TcpListener? _server;
    private readonly MessageHandler _messageHandler;
    private CancellationTokenSource? _cts;
    private readonly ConnectionService _connectionService;

    public StartupService(ILogger<StartupService> logger, IConfiguration config, IOptions<ServerSettings> serverSettings, MessageHandler messageHandler, ConnectionService connectionService)
    {
        _logger = logger;
        _serverSettings = serverSettings;
        _messageHandler = messageHandler;
        _connectionService = connectionService;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var localaddr = IPAddress.Parse(_serverSettings.Value.Host);
        _server = new TcpListener(localaddr, _serverSettings.Value.Port);
        
        _server.Start();
        _logger.LogInformation("Server Started!");
        
        _cts = new CancellationTokenSource();
        
        _ = Task.Run(() => StartListener(_cts.Token), cancellationToken);

        return Task.CompletedTask;
    }

    private async ValueTask StartListener(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                _logger.LogInformation("Waiting for connection...");
                var client = await _server!.AcceptTcpClientAsync(ct);
                
                _logger.LogInformation("Connected!");
                
                _ = Task.Run(() => HandleDeviceAsync(client, ct), ct);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Server Listener stopped.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Server Listener");
            _server?.Stop();
        }
    }

    private async Task HandleDeviceAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        await using (var stream = client.GetStream())
        {
            var buffer = new byte[1024]; 
            
            try
            {
                int bytesRead;
                while ((bytesRead = await stream.ReadAsync(buffer, ct)) != 0)
                {
                    var data = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                    
                    _logger.LogInformation("{Data}: Received on Thread {CurrentManagedThreadId}", data, Environment.CurrentManagedThreadId);

                    await _messageHandler.HandleReceivedMessageAsync(data, Environment.CurrentManagedThreadId, stream, ct);
                }
            }
            catch (IOException) 
            {
                _logger.LogInformation("Client disconnected.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling client");
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping Server...");
        _cts?.Cancel(); 
        _server?.Stop();
        return Task.CompletedTask;
    }
}