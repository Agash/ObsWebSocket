using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using MessagePack;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Tests;

/// <summary>Writes and reads every settings type with all of its properties set, in both wire formats.</summary>
[TestClass]
[SuppressMessage(
    "ApiDesign",
    "RS0030",
    Justification = "Every settings type is tested, a new one without adding it to a list. The tests are never trimmed."
)]
public sealed class SettingsRoundTripTests
{
    /// <summary>Gets the settings types of the library.</summary>
    public static IEnumerable<TestDataRow<Type>> SettingsTypes =>
        typeof(GainFilterSettings)
            .Assembly.GetExportedTypes()
            .Where(type => type.IsSubclassOf(typeof(ObsSettings)))
            .Select(type => new TestDataRow<Type>(type) { DisplayName = type.Name });

    [TestMethod]
    public void SettingsTypes_Library_AreAllTested() =>
        Assert.IsGreaterThan(70, SettingsTypes.Count());

    [TestMethod]
    [DynamicData(nameof(SettingsTypes))]
    public void Settings_EveryPropertySet_SurvivesBothFormats(Type settingsType)
    {
        // ! RoundTrip is a method of this class.
        _ = typeof(SettingsRoundTripTests)
            .GetMethod(nameof(RoundTrip), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(settingsType)
            .Invoke(null, parameters: null);
    }

    private static void RoundTrip<T>()
        where T : class, IObsSettings<T>, new()
    {
        Assert.IsNotEmpty(T.Kind);
        T settings = new();
        PropertyInfo[] properties =
        [
            .. typeof(T)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.IsDefined(typeof(JsonPropertyNameAttribute))),
        ];
        foreach (PropertyInfo property in properties)
        {
            property.SetValue(settings, SampleOf(property.PropertyType));
        }

        JsonNode? written = JsonSerializer.SerializeToNode(settings, T.TypeInfo);
        Assert.IsNotNull(written);
        Assert.AreSequenceEqual(
            properties
                .Select(property => property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name)
                .ToList(),
            [.. written.AsObject().Select(member => member.Key)],
            Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder
        );

        AssertSame(written, written.Deserialize(T.TypeInfo), T.TypeInfo);

        byte[] packed = MessagePackSerializer.Serialize(
            new GetInputSettingsResponseData(
                inputKind: T.Kind,
                inputSettings: JsonSerializer.SerializeToElement(settings, T.TypeInfo)
            ),
            MessagePackWireFormat.Options
        );
        T? unpacked = new ObsPayload(MessagePackWireFormat.Instance, packed)
            .Read<GetInputSettingsResponseData>()
            ?.GetInputSettings(T.TypeInfo);
        AssertSame(written, unpacked, T.TypeInfo);
    }

    private static void AssertSame<T>(JsonNode expected, T? actual, JsonTypeInfo<T> typeInfo)
        where T : class
    {
        Assert.IsNotNull(actual);
        Assert.IsTrue(
            JsonNode.DeepEquals(expected, JsonSerializer.SerializeToNode(actual, typeInfo)),
            typeof(T).Name
        );
    }

    private static object SampleOf(Type type)
    {
        Type value = Nullable.GetUnderlyingType(type) ?? type;
        return value switch
        {
            _ when value == typeof(bool) => true,
            _ when value == typeof(int) => 7,
            _ when value == typeof(long) => 5_000_000_000,
            _ when value == typeof(double) => 0.5,
            _ when value == typeof(string) => "text",
            _ when value == typeof(ObsColor) => new ObsColor(1, 2, 3, 4),
            _ when value == typeof(ObsFrameRate) => new ObsFrameRate(60_000, 1001),
            _ when value == typeof(ObsFontSettings) => new ObsFontSettings
            {
                Face = "Arial",
                Style = "Bold",
                Size = 256,
                Effects = ObsFontEffects.Bold | ObsFontEffects.Underline,
            },
            _ when value.IsEnum => Enum.GetValues(value).Cast<object>().Last(),
            _ when value.IsAssignableFrom(typeof(List<ObsListFile>)) => new List<ObsListFile>
            {
                "a.png",
                new("b.png", "u", Selected: true, Hidden: false),
            },
            _ => value
                .GetProperties(BindingFlags.Public | BindingFlags.Static)
                .First(property => property.PropertyType == value)
                .GetValue(null)
                ?? throw new AssertFailedException($"{value.Name} has no sample."),
        };
    }
}
