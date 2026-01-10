using System.Text;
using System.Text.Json;
using Client.Managers;
using Client.Services;
using Microsoft.Extensions.Hosting;
using Shared.Models;

namespace Client.Workers;

public class ReceiverWorker : BackgroundService
{
    private readonly TcpConnection _connection;
    private readonly ConsoleManager _console;

    public ReceiverWorker(TcpConnection connection, ConsoleManager console)
    {
        _connection = connection;
        _console = console;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var reader = new StreamReader(_connection.Stream, Encoding.UTF8, leaveOpen: true);

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(ct);
                
                if (line == null) 
                {
                    _console.PrintSystem("Server disconnected.");
                    break;
                }

                try
                {
                    var msg = JsonSerializer.Deserialize<MessageModel>(line);
                    _console.PrintServer(msg?.Text);
                }
                catch
                {
                    _console.PrintServer($"[Raw] {line}");
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _console.PrintError(ex.Message);
        }
    }
}