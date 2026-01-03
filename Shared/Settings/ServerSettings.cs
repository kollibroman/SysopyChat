using System.ComponentModel.DataAnnotations;

namespace Shared.Settings;

public sealed class ServerSettings
{
    [Required]
    public required string Host { get; init; }
    
    [Required]
    public required int Port { get; init; }
}