using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Shared.Models;

namespace Server.Helpers;

public class MessageHelper
{
    public static async Task SerializeAndSendMessageAsync(MessageModel message, NetworkStream stream, ILogger logger)
    {
        var serializedString = JsonSerializer.Serialize(message);
        
        var reply = Encoding.ASCII.GetBytes(serializedString + "\n");
        await stream.WriteAsync(reply);
        logger.LogInformation("{Str}: Sent {CurrentManagedThreadId}", serializedString, Environment.CurrentManagedThreadId);
    }
}