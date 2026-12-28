using System.Text.Json;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Serialization;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Tests.Integration;

/// <summary>
/// Asks OBS for the default settings of every kind it has and compares them with the settings types and
/// obs-settings.json.
/// </summary>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class SettingsDefaultsTests(TestContext testContext)
{
    private const int TimeoutMs = 120_000;

    [TestMethod]
    [Timeout(TimeoutMs, CooperativeCancellation = true)]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    public async Task DefaultSettings_EveryKindOfThisObs_MatchTheTypes(SerializationFormat format)
    {
        CancellationToken token = testContext.CancellationToken;
        await using LiveClient live = await LiveClient.ConnectAsync(format, testContext);
        HashSet<string> kinds =
        [
            .. (await live.Client.Inputs.GetInputKindListAsync(new(), token)).InputKinds,
            .. (await live.Client.Filters.GetSourceFilterKindListAsync(token)).SourceFilterKinds,
        ];

        using var schema = JsonDocument.Parse(
            await File.ReadAllBytesAsync(
                Path.Combine(AppContext.BaseDirectory, "obs-settings.json"),
                token
            )
        );
        ILookup<string, JsonElement> values = schema
            .RootElement.GetProperty("values")
            .EnumerateArray()
            .ToLookup(type => type.GetProperty("name").GetString()!);

        List<string> differences = [];
        int compared = 0;
        foreach (JsonElement type in schema.RootElement.GetProperty("settings").EnumerateArray())
        {
            string name = type.GetProperty("name").GetString()!;
            string category = type.GetProperty("category").GetString()!;
            string[] versions =
            [
                .. type.GetProperty("kinds").EnumerateArray().Select(value => value.GetString()!),
            ];
            if (
                category is not ("input" or "filter")
                || !versions.Any(kinds.Contains)
                || !IsOfThisSystem(name)
            )
            {
                continue;
            }

            // OBS lists a filter without its version and takes the version all the same. Inputs have to be in the list.
            string kind = category is "filter" ? versions[0] : versions.First(kinds.Contains);
            HashSet<string> ignored =
            [
                .. schema
                    .RootElement.GetProperty("ignored")
                    .EnumerateArray()
                    .Where(entry =>
                        type.GetProperty("sources")
                            .EnumerateArray()
                            .Any(source =>
                                source.ValueEquals(entry.GetProperty("source").GetString())
                            )
                    )
                    .SelectMany(entry => entry.GetProperty("keys").EnumerateArray())
                    .Select(key => key.GetString()!),
            ];

            JsonElement defaults = category is "input"
                ? (await live.Client.Inputs.GetInputDefaultSettingsAsync(new(kind), token))
                    .DefaultInputSettings!
                    .Value
                : (await live.Client.Filters.GetSourceFilterDefaultSettingsAsync(new(kind), token))
                    .DefaultFilterSettings!
                    .Value;
            Compare(
                kind,
                name,
                defaults,
                type.GetProperty("properties"),
                values,
                ignored,
                differences
            );
            compared++;
        }

        testContext.WriteLine($"{compared} of {kinds.Count} kinds compared");
        foreach (string difference in differences)
        {
            testContext.WriteLine(difference);
        }

        Assert.IsGreaterThan(20, compared);
        Assert.IsEmpty(differences, string.Join(Environment.NewLine, differences));
    }

    // Windows and macOS both have a window_capture, with settings of their own.
    private static bool IsOfThisSystem(string settingsType) =>
        settingsType switch
        {
            nameof(MacWindowCaptureSettings) => OperatingSystem.IsMacOS(),
            nameof(WindowCaptureSettings) => OperatingSystem.IsWindows(),
            _ => true,
        };

    private static void Compare(
        string kind,
        string typeName,
        JsonElement defaults,
        JsonElement properties,
        ILookup<string, JsonElement> values,
        HashSet<string> ignored,
        List<string> differences
    )
    {
        Type settingsType = typeof(ObsSettings).Assembly.GetType(
            $"{typeof(ObsSettings).Namespace}.{typeName}",
            throwOnError: true
        )!;
        var settings = (ObsSettings)
            JsonSerializer.Deserialize(
                defaults,
                ObsWebSocketSettingsJsonContext.Default.GetTypeInfo(settingsType)!
            )!;
        differences.AddRange(
            (settings.ExtensionData ?? new Dictionary<string, JsonElement>())
                .Where(unknown => !ignored.Contains(unknown.Key))
                .Select(unknown =>
                    $"{kind}: OBS has {unknown.Key} = {unknown.Value}, which {typeName} does not"
                )
        );

        foreach (JsonElement property in properties.EnumerateArray())
        {
            string key = property.GetProperty("key").GetString()!;
            if (
                !property.TryGetProperty("default", out JsonElement expected)
                || !defaults.TryGetProperty(key, out JsonElement actual)
            )
            {
                continue;
            }

            JsonElement named = values[property.GetProperty("type").GetString()!]
                .SelectMany(type => type.GetProperty("values").EnumerateArray())
                .FirstOrDefault(value =>
                    value.GetProperty("name").GetString() == expected.ToString()
                );
            if (named.ValueKind is not JsonValueKind.Undefined)
            {
                expected = named.GetProperty("value");
            }

            bool same =
                expected.ValueKind is JsonValueKind.Number
                && actual.ValueKind is JsonValueKind.Number
                    ? Math.Abs(expected.GetDouble() - actual.GetDouble()) < 1e-6
                    : JsonElement.DeepEquals(expected, actual);
            if (!same)
            {
                differences.Add($"{kind}: {key} is {actual}, not {expected}");
            }
        }
    }
}
