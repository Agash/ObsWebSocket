using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Hosting;
using ObsWebSocket.Core;

namespace ObsWebSocket.Sample;

/// <summary>Connects to OBS and runs one command, or the ones typed in.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "The service container creates it.")]
internal sealed class ObsConsole(
    ObsWebSocketClient client,
    ObsCommands commands,
    IHostApplicationLifetime lifetime,
    string[] command
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        client.Disconnected += (_, e) =>
        {
            if (e.WillReconnect)
            {
                Console.WriteLine($"Lost OBS, trying again: {e.ReasonException?.Message}");
            }
        };

        try
        {
            await client.ConnectAsync(stoppingToken);
            if (command.Length > 0)
            {
                await RunAsync(command, stoppingToken);
            }
            else
            {
                await ReadCommandsAsync(stoppingToken);
            }

            await client.DisconnectAsync(cancellationToken: stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Ctrl+C.
        }
        catch (AuthenticationFailureException)
        {
            Fail("OBS refused the password. Set Obs__Password to the one of the WebSocket server.");
        }
        catch (ObsWebSocketException exception)
        {
            Fail(exception.Message);
        }
        finally
        {
            lifetime.StopApplication();
        }
    }

    private static void Fail(string message)
    {
        Environment.ExitCode = 1;
        Console.Error.WriteLine(message);
    }

    private async Task ReadCommandsAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Connected. Type 'help' for the commands and 'exit' to leave.");
        while (true)
        {
            Console.Write("> ");
            string? line = await Console.In.ReadLineAsync(cancellationToken);
            if (line is null or "exit")
            {
                return;
            }

            string[] words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 0)
            {
                await RunAsync(words, cancellationToken);
            }
        }
    }

    private async Task RunAsync(string[] words, CancellationToken cancellationToken)
    {
        try
        {
            if (!await commands.RunAsync(words[0], words[1..], cancellationToken))
            {
                Fail($"There is no command '{string.Join(' ', words)}'. See 'help'.");
            }
        }
        catch (ObsWebSocketRequestException exception)
        {
            Fail($"{exception.RequestType}: {exception.StatusCode} {exception.Comment}");
        }
        catch (ObsWebSocketException exception)
        {
            // Not connected, no answer in time, or data of another shape. The next command may work.
            Fail(exception.Message);
        }
    }
}
