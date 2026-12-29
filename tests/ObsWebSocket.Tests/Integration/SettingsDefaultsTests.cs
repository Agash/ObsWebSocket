using System.Globalization;
using System.Text.Json;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Serialization;
using ObsWebSocket.Core.Settings;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests.Integration;

/// <summary>
/// Asks OBS for the default settings of every kind it has and compares them with the settings types and
/// obs-settings.json.
/// </summary>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class SettingsDefaultsTests(TestContext testContext) : LiveTest(testContext)
{
    [TestMethod]
    [BothFormats]
    public async Task DefaultSettings_EveryKindOfThisObs_MatchTheTypes(SerializationFormat format)
    {
        CancellationToken token = Token;
        LiveScene live = await ArrangeAsync(format);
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
            .ToLookup(type => type.Text("name"));

        List<string> differences = [];
        int compared = 0;
        foreach (JsonElement type in schema.RootElement.GetProperty("settings").EnumerateArray())
        {
            string name = type.Text("name");
            string category = type.Text("category");
            string[] versions =
            [
                .. type.GetProperty("kinds").EnumerateArray().Select(value => value.Text()),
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
                    .Select(key => key.Text()),
            ];

            JsonElement? defaults = category is "input"
                ? (
                    await live.Client.Inputs.GetInputDefaultSettingsAsync(new(kind), token)
                ).DefaultInputSettings
                : (
                    await live.Client.Filters.GetSourceFilterDefaultSettingsAsync(new(kind), token)
                ).DefaultFilterSettings;
            Compare(
                kind,
                name,
                Wire.Required(defaults),
                type.GetProperty("properties"),
                values,
                ignored,
                differences
            );
            compared++;
        }

        TestContext.WriteLine(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{compared} of {kinds.Count} kinds compared"
            )
        );
        foreach (string difference in differences)
        {
            TestContext.WriteLine(difference);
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
        ObsSettings settings =
            ObsWebSocketSettingsJsonContext.Default.GetTypeInfo(
                typeof(ObsSettings).Assembly.GetType($"{typeof(ObsSettings).Namespace}.{typeName}")
                    ?? throw new AssertFailedException($"There is no {typeName}.")
            )
                is { } typeInfo
            && defaults.Deserialize(typeInfo) is ObsSettings read
                ? read
                : throw new AssertFailedException($"{typeName} could not be read.");
        differences.AddRange(
            (settings.ExtensionData ?? new Dictionary<string, JsonElement>())
                .Where(unknown => !ignored.Contains(unknown.Key))
                .Select(unknown =>
                    $"{kind}: OBS has {unknown.Key} = {unknown.Value}, which {typeName} does not"
                )
        );

        foreach (JsonElement property in properties.EnumerateArray())
        {
            string key = property.Text("key");
            if (
                !property.TryGetProperty("default", out JsonElement expected)
                || !defaults.TryGetProperty(key, out JsonElement actual)
            )
            {
                continue;
            }

            JsonElement named = values[property.Text("type")]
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
