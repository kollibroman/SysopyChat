using System.ComponentModel.DataAnnotations;

namespace Server.Settings;

public sealed class ServerSettings
{
    [Required]
    public required string Host { get; init; }
    
    [Required]
    public required int Port { get; init; }
}