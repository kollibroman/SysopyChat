using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Server.Services;
using Server.Settings;

var builder = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .AddEnvironmentVariables()
    .Build();

var host = new HostBuilder()
    .ConfigureAppConfiguration(x =>
    {
                    
    })
    .ConfigureLogging(x =>
    {
        x.AddSerilog(Log.Logger);
    })
    .ConfigureServices(services =>
    {
        services.AddHostedService<StartupService>();
        
        services.AddSerilog((context, configuration) =>
            configuration.ReadFrom.Configuration(builder));
        
        services.AddOptions<ServerSettings>()
            .Bind(builder.GetSection("ServerSettings"))
            .ValidateDataAnnotations()  
            .ValidateOnStart();
    })
    .UseConsoleLifetime()
    .UseSerilog();

var app = host.Build();

using(app)
{
    await app.RunAsync();
}