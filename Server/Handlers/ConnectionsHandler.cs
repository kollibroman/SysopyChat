using System.Threading.Channels;
using Shared.Models;

namespace Server.Handlers;

public record ConnectionsHandler
{
    public List<Connection> Connections { get; set; } = [];

    public record Connection
    {
        public required int CurrentThreadId { get; init; }
        public required int Port { get; init; }
        public required Channel<MessageModel> Channel { get; init; }
    }
}