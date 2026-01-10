using System.Text;
using System.Text.Json;
using Client.Managers;
using Client.Settings;
using Client.UI;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shared.Models;
using Shared.Settings;
using Spectre.Console;

namespace Client.Services;

public class StartupService : BackgroundService
{
    private readonly ClientSettings _clientSettings;
    private readonly ConsoleManager _consoleManager;
    private readonly TcpConnection _connection;

    public StartupService(ClientSettings clientSettings, ConsoleManager consoleManager, TcpConnection connection)
    {
        _clientSettings = clientSettings;
        _consoleManager = consoleManager;
        _connection = connection;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var destinationPort = 0;
        
        LayoutBuilder.BuildStarterPanel();
        _consoleManager.PrintSystem($"Listening on port {_clientSettings.Port}");
        
        await Task.Yield();
        
        while (!ct.IsCancellationRequested)
        {
            var textToSend = await _consoleManager.ReadInputAsync(ct);

            if (textToSend.Contains("?Connect", StringComparison.CurrentCultureIgnoreCase))
            {
                destinationPort = int.Parse(textToSend.Split(' ')[1]);
                _consoleManager.PrintMe($"[red]Chosen {destinationPort} as message destination[/]");
                continue;
            }

            if (string.IsNullOrWhiteSpace(textToSend))
            {
                continue;
            }

            var message = new MessageModel
            {
                SourcePort = _clientSettings.Port,
                DestinationPort = destinationPort,
                Text = textToSend
            };

            var json = JsonSerializer.Serialize(message);
            var buffer = Encoding.UTF8.GetBytes(json + "\n");

            try
            {
                await _connection.Stream.WriteAsync(buffer, ct);
                _consoleManager.PrintMe(textToSend);
            }
            catch (Exception ex)
            {
                _consoleManager.PrintError($"Send Failed: {ex.Message}");
                break;
            }
        }
    }
}