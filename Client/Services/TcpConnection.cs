using System.Net.Sockets;
using Client.Settings;
using Microsoft.Extensions.Options;
using Shared.Settings;

namespace Client.Services;

public class TcpConnection
{
    public TcpClient Client { get; }
    public NetworkStream Stream { get; }
    
    private readonly IOptions<ServerSettings> _settings;
    
    public TcpConnection(IOptions<ServerSettings> settings)
    {
        _settings = settings;
        
        Client = new TcpClient();
        Client.Connect(_settings.Value.Host, _settings.Value.Port); 
        Stream = Client.GetStream();
    }

    public void Dispose()
    {
        Stream.Dispose();
        Client.Dispose();
    }
}