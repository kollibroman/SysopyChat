using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Server.Settings;

namespace Server.Services;

public class StartupService : IHostedService
{
    private readonly ILogger<StartupService> _logger;
    private readonly IConfiguration _config;
    private readonly IOptions<ServerSettings> _serverSettings;
    private TcpListener? _server;

    public StartupService(ILogger<StartupService> logger, IConfiguration config, IOptions<ServerSettings> serverSettings)
    {
        _logger = logger;
        _config = config;
        _serverSettings = serverSettings;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var localaddr = IPAddress.Parse(_serverSettings.Value.Host);
        _server = new TcpListener(localaddr, _serverSettings.Value.Port);
        _server.Start();
        _logger.LogInformation("Server Started!");
        await StartListener();
    }

    private async Task StartListener()
    {
        try
        {
            while (true)
            {
                _logger.LogInformation("Waiting for connection...");
                var client = await _server.AcceptTcpClientAsync();
                _logger.LogInformation("Connected!");

                var t = new Thread(HandleDevice);
                t.Start(client);
            }
        }
        catch (SocketException ex)
        {
            _logger.LogInformation("SocketException: {0}", ex);
            _server?.Stop();
        }
    }

    private void HandleDevice(object obj)
    {
        var client = (TcpClient)obj;
        var stream = client.GetStream();

        var bytes = new byte[256];
        
        try
        {
            int i;
            while ((i = stream.Read(bytes, 0, bytes.Length)) != 0)
            {
                var hex = BitConverter.ToString(bytes);
                var data = Encoding.ASCII.GetString(bytes, 0, i);
                _logger.LogInformation("{Data}: Sent {CurrentManagedThreadId}", data, Environment.CurrentManagedThreadId);

                var str = "My device";
                var reply = Encoding.ASCII.GetBytes(str);
                stream.WriteAsync(reply, 0, reply.Length);
                _logger.LogInformation("{Str}: Sent {CurrentManagedThreadId}", str, Environment.CurrentManagedThreadId);
            }
        }
        catch (Exception ex)
        {
             _logger.LogInformation($"Exception: {ex.Message}");
             client.Close();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
    }
}