namespace Server.Persistence.Domain;

public class MessageEntity
{
    public Guid Id { get; set; }
    public required int SourcePort { get; init; }
    public required int DestinationPort { get; init; }
    public required string Text { get; init; }

    public required DateTime SentAt { get; init; }
}