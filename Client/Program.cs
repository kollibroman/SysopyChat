using Client.Managers;
using Client.Services;
using Client.Settings;
using Client.Workers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared.Settings;

internal class Program
{
    static async Task Main()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json")
            .AddEnvironmentVariables()
            .Build();
        
        var host = new HostBuilder()
            .ConfigureServices(services =>
            {
                services
                    .AddHostedService<ReceiverWorker>()
                    .AddHostedService<StartupService>();

                services
                    .AddSingleton<ConsoleManager>()
                    .AddSingleton<TcpConnection>()
                    .AddSingleton<ClientSettings>();
                
                services.AddOptions<ServerSettings>()
                    .Bind(builder.GetSection("ServerSettings"))
                    .ValidateDataAnnotations()  
                    .ValidateOnStart();
            })
            .UseConsoleLifetime();

        var app = host.Build();

        using(app)
        {
            await app.RunAsync();
        }
    }
}