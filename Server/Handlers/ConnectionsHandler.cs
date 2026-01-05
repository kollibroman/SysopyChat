namespace Server.Handlers;

public record ConnectionsHandler
{
    public List<Connection> Connections { get; set; } = [];

    public record Connection
    {
        public required int CurrentThreadId { get; init; }
        public required int Port { get; init; }
    }
}