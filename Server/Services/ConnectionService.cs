using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Server.Handlers;
using Server.Helpers;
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

    public async ValueTask HandleConnectionAsync(int sourcePort, int currentThreadId, NetworkStream stream, CancellationToken ct)
    {
        Channel<MessageModel>? channel;
        
        lock (_connectionsHandler.Connections)
        {
            if (_connectionsHandler.Connections.Any(x => x.Port == sourcePort))
            {
                _logger.LogInformation("Client is already connected, returning!");
                return;
            }
            
            _logger.LogInformation("Client {CurrentThreadId} connected!", currentThreadId);
            
            channel = Channel.CreateBounded<MessageModel>(
                new BoundedChannelOptions(25)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleReader = true,
                    SingleWriter = false,
                });
            
            _connectionsHandler.Connections.Add(new ConnectionsHandler.Connection
            {
                CurrentThreadId = currentThreadId,
                Port = sourcePort,
                Channel = channel
            });
        }
        
        var message = new MessageModel
        {
            Text = "GOY CHAT CONNECTED",
            SourcePort = _serverSettings.Value.Port,
            DestinationPort = sourcePort
        };
        
        _ = Task.Run(() => ProcessIncomingMessagesAsync(channel!, stream, ct));

        await MessageHelper.SerializeAndSendMessageAsync(message, stream, _logger);
        
        await SendAvailableDevicesToWorkerAsync(sourcePort, stream);
    }
    
    private async Task ProcessIncomingMessagesAsync(Channel<MessageModel> channel, NetworkStream stream, CancellationToken ct)
    {
        await foreach (var message in channel.Reader.ReadAllAsync(ct))
        {
            await MessageHelper.SerializeAndSendMessageAsync(message, stream, _logger);
        }
    }

    public List<ConnectionsHandler.Connection> GetOpenConnections()
    {
        lock (_connectionsHandler.Connections)
        {
            return _connectionsHandler.Connections.ToList();
        }
    }
    
    private async ValueTask SendAvailableDevicesToWorkerAsync(int sourcePort, NetworkStream stream)
    {
        var openConnections = GetOpenConnections();

        var filteredOpenConnections = openConnections
            .Except([ openConnections.First(x => x.Port == sourcePort) ])
            .ToList();
            
        
        if (filteredOpenConnections.Count == 0)
        {
            _logger.LogInformation("Only one client is connected, returning");
            return;
        }

        var message = new MessageModel
        {
            SourcePort = 0,
            DestinationPort = 0,
            Text = $"\n Available connections: {string.Join("\n", filteredOpenConnections.Select(x => x.Port))}"
        };

        await MessageHelper.SerializeAndSendMessageAsync(message, stream, _logger);
    }
}