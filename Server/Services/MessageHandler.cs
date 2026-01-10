using System.Net.Sockets;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Server.Helpers;
using Server.Persistence;
using Server.Persistence.Domain;
using Shared.Models;

namespace Server.Services;

public class MessageHandler
{
    private readonly IDbContextFactory<ChatDbContext>  _dbContextFactory;
    private readonly ConnectionService _connectionService;
    private readonly ILogger<MessageHandler> _logger;

    public MessageHandler(IDbContextFactory<ChatDbContext> dbContextFactory, ConnectionService connectionService, ILogger<MessageHandler> logger)
    {
        _dbContextFactory = dbContextFactory;
        _connectionService = connectionService;
        _logger = logger;
    }

    public async ValueTask HandleReceivedMessageAsync(string data, int currentThreadId, NetworkStream stream)
    {
        var deserializedData = JsonSerializer.Deserialize<MessageModel>(data);

        if (deserializedData == null)
        {
            _logger.LogInformation("Received null message");
            return;
        }
                
        await _connectionService.HandleConnectionAsync(deserializedData.SourcePort, currentThreadId, stream);

        var openConnections = _connectionService.GetOpenConnections();

        if (openConnections.FirstOrDefault(x => x.Port == deserializedData.SourcePort) == null)
        {
            _logger.LogInformation("Couldn't find receiver on port: {Port}", deserializedData.DestinationPort);
            return;
        }
        
        await using var context = await _dbContextFactory.CreateDbContextAsync();

        var entity = new MessageEntity
        {
            SourcePort = deserializedData.SourcePort,
            DestinationPort = deserializedData.DestinationPort,
            Text = deserializedData.Text,
            SentAt = DateTime.Now
        };

        await context.AddAsync(entity);
        await context.SaveChangesAsync();
    }

    public async ValueTask SendAvailableDevicesToWorkerAsync(NetworkStream stream)
    {
        var openConnections = _connectionService.GetOpenConnections();

        if (openConnections.Count < 2)
        {
            _logger.LogInformation("Only one client is connected, returning");
            return;
        }

        var message = new MessageModel
        {
            SourcePort = 0,
            DestinationPort = 0,
            Text = $"\n Available connections: {string.Join("\n", openConnections.Select(x => x.Port))}"
        };

        await MessageHelper.SerializeAndSendMessageAsync(message, stream, _logger);
    }
}