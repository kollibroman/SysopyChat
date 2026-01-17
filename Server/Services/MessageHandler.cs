using System.Net.Sockets;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Server.Persistence;
using Server.Persistence.Domain;
using Shared.Models;

namespace Server.Services;

public class MessageHandler
{
    private readonly IDbContextFactory<ChatDbContext>  _dbContextFactory;
    private readonly ConnectionService _connectionService;
    private readonly ILogger<MessageHandler> _logger;
    private readonly RoutingService _routingService;

    public MessageHandler(IDbContextFactory<ChatDbContext> dbContextFactory, ConnectionService connectionService, ILogger<MessageHandler> logger, RoutingService routingService)
    {
        _dbContextFactory = dbContextFactory;
        _connectionService = connectionService;
        _logger = logger;
        _routingService = routingService;
    }

    public async ValueTask HandleReceivedMessageAsync(string data, int currentThreadId, NetworkStream stream, CancellationToken ct)
    {
        var deserializedData = JsonSerializer.Deserialize<MessageModel>(data);

        if (deserializedData == null)
        {
            _logger.LogInformation("Received null message");
            return;
        }
                
        await _connectionService.HandleConnectionAsync(deserializedData.SourcePort, currentThreadId, stream, ct);

        var openConnections = _connectionService.GetOpenConnections();

        if (openConnections.FirstOrDefault(x => x.Port == deserializedData.DestinationPort) == null)
        {
            _logger.LogInformation("Couldn't find receiver on port: {Port}", deserializedData.DestinationPort);
            return;
        }
        
        await using var context = await _dbContextFactory.CreateDbContextAsync(ct);

        var entity = new MessageEntity
        {
            SourcePort = deserializedData.SourcePort,
            DestinationPort = deserializedData.DestinationPort,
            Text = deserializedData.Text,
            SentAt = DateTime.Now
        };

        await context.AddAsync(entity, ct);
        await context.SaveChangesAsync(ct);
        
        await _routingService.RouteMessage(deserializedData);
    }
}