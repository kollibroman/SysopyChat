using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Server.Handlers;
using Shared.Models;
using Shared.Settings;

namespace Server.Services;

public class StartupService : IHostedService
{
    private readonly ILogger<StartupService> _logger;
    private readonly IConfiguration _config;
    private readonly IOptions<ServerSettings> _serverSettings;
    private readonly ConnectionsHandler  _connectionsHandler;
    private TcpListener? _server;

    public StartupService(ILogger<StartupService> logger, IConfiguration config, IOptions<ServerSettings> serverSettings, ConnectionsHandler connectionsHandler)
    {
        _logger = logger;
        _config = config;
        _serverSettings = serverSettings;
        _connectionsHandler = connectionsHandler;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var localaddr = IPAddress.Parse(_serverSettings.Value.Host);
        _server = new TcpListener(localaddr, _serverSettings.Value.Port);
        _server.Start();
        _logger.LogInformation("Server Started!");
        await StartListener();
    }

    private async Task StartListener()
    {
        try
        {
            while (true)
            {
                _logger.LogInformation("Waiting for connection...");
                var client = await _server.AcceptTcpClientAsync();
                _logger.LogInformation("Connected!");

                var t = new Thread(HandleDevice);
                t.Start(client);
            }
        }
        catch (SocketException ex)
        {
            _logger.LogInformation("SocketException: {0}", ex);
            _server?.Stop();
        }
    }

    private void HandleDevice(object obj)
    {
        var client = (TcpClient)obj;
        var stream = client.GetStream();

        var bytes = new byte[256];
        
        try
        {
            int i;
            while ((i = stream.Read(bytes, 0, bytes.Length)) != 0)
            {
                var hex = BitConverter.ToString(bytes);
                var data = Encoding.ASCII.GetString(bytes, 0, i);
                _logger.LogInformation("{Data}: Sent {CurrentManagedThreadId}", data, Environment.CurrentManagedThreadId);

                var deserializedData = JsonSerializer.Deserialize<MessageModel>(data);
                
                _connectionsHandler.Connections.Add(new ConnectionsHandler.Connection
                {
                    Id = Guid.NewGuid(),
                    Port = deserializedData.SourcePort
                });
                
                var message = new MessageModel
                {
                    Id = Guid.NewGuid(),
                    Text = "GOY CHAT CONNECTED",
                    SourcePort = _serverSettings.Value.Port,
                    DestinationPort = deserializedData.SourcePort
                };

                var serializedString = JsonSerializer.Serialize(message);
                    
                var reply = Encoding.ASCII.GetBytes(serializedString);
                stream.WriteAsync(reply, 0, reply.Length);
                _logger.LogInformation("{Str}: Sent {CurrentManagedThreadId}", serializedString, Environment.CurrentManagedThreadId);
            }
        }
        catch (Exception ex)
        {
             _logger.LogInformation("Exception: {ExMessage}", ex.Message);
             client.Close();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
    }
}