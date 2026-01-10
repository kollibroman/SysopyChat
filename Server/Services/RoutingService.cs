using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Shared.Models;

namespace Server.Services;

public class RoutingService
{
    private readonly ConnectionService _connectionService;
    private readonly ILogger<RoutingService> _logger;
    
    public RoutingService(ConnectionService connectionService, ILogger<RoutingService> logger)
    {
        _connectionService = connectionService;
        _logger = logger;
    }

    public async ValueTask RouteMessage(MessageModel model)
    {
        var connections = _connectionService.GetOpenConnections();
        
        var destinationConnection = connections.FirstOrDefault(x => x.Port == model.DestinationPort);

        if (destinationConnection is null)
        {
            _logger.LogError("Could not find destination port {ModelDestinationPort}", model.DestinationPort);
            return;
        }

        await WriteMessageToChannelAsync(destinationConnection.Channel, model);
    }

    private async Task WriteMessageToChannelAsync(Channel<MessageModel> channel, MessageModel model)
    {
        var channelWriter = channel.Writer;
        
        await channelWriter.WriteAsync(model);
    }
}