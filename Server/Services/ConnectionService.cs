using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Server.Handlers;
using Shared.Models;
using Shared.Settings;

namespace Server.Services;

public class ConnectionService
{
    private readonly ConnectionsHandler _connectionsHandler;
    private readonly IOptions<ServerSettings> _serverSettings;
    private readonly ILogger<ConnectionService> _logger;

    public ConnectionService(ConnectionsHandler connectionsHandler, IOptions<ServerSettings> serverSettings, ILogger<ConnectionService> logger)
    {
        _connectionsHandler = connectionsHandler;
        _serverSettings = serverSettings;
        _logger = logger;
    }

    public async ValueTask HandleConnectionAsync(int sourcePort, int currentThreadId, NetworkStream stream)
    {
        lock (_connectionsHandler.Connections)
        {
            if (_connectionsHandler.Connections.Any(x => x.Port == sourcePort))
            {
                _logger.LogInformation("Client with port exists, returning!");
                return;
            }
            
            _logger.LogInformation("Client {CurrentThreadId} connected!", currentThreadId);
            
            _connectionsHandler.Connections.Add(new ConnectionsHandler.Connection
            {
                CurrentThreadId = currentThreadId,
                Port = sourcePort
            });
        }
        
        var message = new MessageModel
        {
            Text = "GOY CHAT CONNECTED",
            SourcePort = _serverSettings.Value.Port,
            DestinationPort = sourcePort
        };

        var serializedString = JsonSerializer.Serialize(message);
        
        var reply = Encoding.ASCII.GetBytes(serializedString);
        await stream.WriteAsync(reply);
        _logger.LogInformation("{Str}: Sent {CurrentManagedThreadId}", serializedString, Environment.CurrentManagedThreadId);
    }

    public List<ConnectionsHandler.Connection> GetOpenConnections()
    {
        lock (_connectionsHandler.Connections)
        {
            return _connectionsHandler.Connections;
        }
    }
}