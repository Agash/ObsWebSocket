using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ObsWebSocket.Core;
using ObsWebSocket.Sample;

// Settings come from appsettings.json, environment variables (Obs__Password) and arguments (--Obs:Password=...).
// What is left of the arguments is a command: "dotnet run -- scene Intro" runs it and ends.
string[] command = [.. args.Where(static arg => !arg.StartsWith("--", StringComparison.Ordinal))];
HostApplicationBuilder builder = Host.CreateApplicationBuilder(
    new HostApplicationBuilderSettings
    {
        Args = [.. args.Except(command, StringComparer.Ordinal)],
        ContentRootPath = AppContext.BaseDirectory,
    }
);

builder.Services.Configure<ObsWebSocketClientOptions>(builder.Configuration.GetSection("Obs"));

// An application that only wants to stay connected adds WithAutoConnect() here. This one connects itself to be able
// to say what went wrong.
_ = builder.Services.AddObsWebSocketClient();
_ = builder.Services.AddSingleton<ObsCommands>();
_ = builder.Services.AddHostedService(services =>
    ActivatorUtilities.CreateInstance<ObsConsole>(services, [command])
);

await builder.Build().RunAsync();
