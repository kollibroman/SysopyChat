namespace Shared.Models;

public record MessageModel
{
    public required Guid Id { get; init; }
    public required int SourcePort { get; init; }
    public required int DestinationPort { get; init; }
    public required string Text { get; init; }
}