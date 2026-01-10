using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Server.Handlers;
using Server.Persistence;
using Server.Services;
using Shared.Settings;

var builder = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .AddEnvironmentVariables()
    .Build();

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(Directory.GetCurrentDirectory() + "/logs/Log.txt")
    .CreateLogger();

var host = new HostBuilder()
    .ConfigureLogging(x =>
    {
        x.AddSerilog();
    })
    .ConfigureServices(services =>
    {
        services.AddHostedService<StartupService>();
        
        var connStr = builder.GetConnectionString("DefaultConnection");
        
        services.AddDbContextFactory<ChatDbContext>((sp, options) =>
        {
            options.UseSqlite(connStr);
        });
        
        services.AddSerilog((context, configuration) =>
            configuration.ReadFrom.Configuration(builder));

        services
            .AddSingleton<RoutingService>()
            .AddSingleton<MessageHandler>()
            .AddSingleton<ConnectionService>()
            .AddSingleton<ConnectionsHandler>();
        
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