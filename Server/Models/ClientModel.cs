namespace Server.Models;

public record ClientModel
{
    public required Guid ClientId { get; init; }
    public required int ClientPort { get; init; }
}