using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Client.Settings;
using Client.UI;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shared.Models;
using Shared.Settings;

namespace Client.Services;

public class StartupService : IHostedService
{
    private readonly IOptions<ServerSettings> _serverSettings;
    private readonly ClientSettings _clientSettings;

    public StartupService(IOptions<ServerSettings> serverSettings, ClientSettings clientSettings)
    {
        _serverSettings = serverSettings;
        _clientSettings = clientSettings;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        LayoutBuilder.BuildStarterPanel();
        
        var client = new TcpClient();
        await client.ConnectAsync(_serverSettings.Value.Host, _serverSettings.Value.Port, ct);
        
        ConsoleUtil.ShowPanelWithMessage($"Connected to server {client.Client.RemoteEndPoint.Serialize()}");
        
        var stream = client.GetStream();

        var message = new MessageModel
        {
            SourcePort = _clientSettings.Port,
            DestinationPort = 0,
            Text = "I am connecting my ending to you"
        };
        
        var serializedMessage = JsonSerializer.Serialize(message);
        var buffer = Encoding.ASCII.GetBytes(serializedMessage);
        
        await stream.WriteAsync(buffer, ct);
        ConsoleUtil.ShowPanelWithMessage($"Sent message: {serializedMessage}");
        
        var readBuffer = new byte[1024];
        
        var bytesRead = await stream.ReadAsync(readBuffer, ct);
        
        var response = Encoding.ASCII.GetString(readBuffer, 0, bytesRead);
        var deserializedResponse = JsonSerializer.Deserialize<MessageModel>(response);
        
        ConsoleUtil.ShowPanelWithMessage($"Server replied: {deserializedResponse?.Text}");
        
        stream.Close();
        client.Close();
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}