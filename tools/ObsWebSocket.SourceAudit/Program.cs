using ObsWebSocket.Codegen.Tasks.Settings;
using ObsWebSocket.SourceAudit;

if (args is not [string settingsSchema, string obsStudio, ..])
{
    await Console.Error.WriteLineAsync(
        "usage: ObsWebSocket.SourceAudit <obs-settings.json> <obs-studio, with its submodules> [<obs-websocket>]"
    );
    return 2;
}

string obsWebSocket = args is [_, _, string clone, ..]
    ? clone
    : Path.Combine(obsStudio, "plugins", "obs-websocket");

AuditReport report = new();
await ProtocolTypesAudit.RunAsync(obsWebSocket, obsStudio, report);
await new SettingsAudit(
    SettingsSchema.Parse(await File.ReadAllTextAsync(settingsSchema)),
    obsStudio,
    report
).RunAsync();

await report.WriteAsync(Console.Out);
return report.Failed ? 1 : 0;
