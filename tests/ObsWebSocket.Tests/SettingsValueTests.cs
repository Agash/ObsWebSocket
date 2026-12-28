using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Settings;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>The values settings are made of, as OBS stores them.</summary>
[TestClass]
public sealed class SettingsValueTests
{
    [TestMethod]
    public void ObsColor_Value_HasRedInTheLowestByte()
    {
        ObsColor color = new(0x11, 0x22, 0x33, 0x44);

        Assert.AreEqual(0x44332211u, color.Value);
        Assert.AreEqual(color, ObsColor.FromValue(0x44332211));
        Assert.AreEqual("#11223344", color.ToString());
        Assert.AreEqual("#FF0000", new ObsColor(255, 0, 0).ToString());
    }

    [TestMethod]
    public void ObsColor_SystemColor_ConvertsBothWays()
    {
        var orange = Color.FromArgb(200, 255, 128, 0);

        var color = ObsColor.FromColor(orange);

        Assert.AreEqual(new ObsColor(255, 128, 0, 200), color);
        Assert.AreEqual(orange, color.ToColor());
    }

    [TestMethod]
    [DataRow("4294901760", DisplayName = "Unsigned")]
    [DataRow("-65536", DisplayName = "Signed")]
    [DataRow("4294901760.0", DisplayName = "With a fraction")]
    public void ObsColor_AnyFormObsStores_Reads(string number)
    {
        ColorSourceSettings settings = Read<ColorSourceSettings>($$"""{"color":{{number}}}""");

        Assert.AreEqual(new ObsColor(0, 0, 255), settings.Color);
    }

    [TestMethod]
    public void WholeNumber_WithAFraction_Reads()
    {
        // OBS keeps some whole numbers as floating point, and so does a plug-in or script that set them.
        BrowserSourceSettings settings = Read<BrowserSourceSettings>(
            """{"width":1280.0,"fps":59.94}"""
        );

        Assert.AreEqual(1280, settings.Width);
        Assert.AreEqual(59, settings.Fps);
    }

    [TestMethod]
    [DataRow("""{"width":"wide"}""")]
    [DataRow("""{"width":1e30}""")]
    [DataRow("""{"width":3000000000}""")]
    public void WholeNumber_NotOne_Throws(string json) =>
        _ = Assert.ThrowsExactly<JsonException>(() => Read<BrowserSourceSettings>(json));

    [TestMethod]
    public void ObsFrameRate_FramesPerSecond_Divides()
    {
        Assert.AreEqual(59.94, new ObsFrameRate(60_000, 1001).FramesPerSecond, 0.01);
        Assert.AreEqual(30, new ObsFrameRate(30).FramesPerSecond);
        Assert.AreEqual(0, new ObsFrameRate(30, 0).FramesPerSecond);
    }

    [TestMethod]
    public void TextValue_Unknown_IsKept()
    {
        SwipeTransitionSettings settings = Read<SwipeTransitionSettings>(
            """{"direction":"diagonal"}"""
        );

        Assert.AreEqual("diagonal", settings.Direction!.Value.Value);
        Assert.AreNotEqual(TransitionDirection.Left, settings.Direction);
        Assert.AreEqual("""{"direction":"diagonal"}""", Write(settings));
    }

    [TestMethod]
    public void NumberValue_Unknown_IsKept()
    {
        BrowserSourceSettings settings = Read<BrowserSourceSettings>(
            """{"webpage_control_level":42}"""
        );

        Assert.AreEqual((BrowserPageAccess)42, settings.PageAccess);
        Assert.AreEqual("""{"webpage_control_level":42}""", Write(settings));
    }

    [TestMethod]
    public void UnknownSetting_ReadAndWritten_IsKept()
    {
        const string Json = """{"url":"not a: valid address","added_later":{"a":[1,2]}}""";

        BrowserSourceSettings settings = Read<BrowserSourceSettings>(Json);

        Assert.AreEqual("not a: valid address", settings.Url);
        Assert.IsTrue(settings.ExtensionData!.ContainsKey("added_later"));
        Assert.AreEqual(Json, Write(settings));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task OwnSettingsType_ImplementsTheInterface_IsTakenLikeOneOfTheLibrary()
    {
        FakeObsServer server = new FakeObsServer()
            .Returns("CreateInput", """{"inputUuid":"u","sceneItemId":1}""")
            .Returns(
                "GetInputSettings",
                """{"inputKind":"clock_source","inputSettings":{"zone":"UTC"}}"""
            );
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        _ = await fake.Client.Inputs.CreateInputAsync(
            "Live",
            "Clock",
            new ClockSettings { Zone = "Europe/Berlin" },
            cancellationToken: TestContext.CancellationToken
        );
        ClockSettings read = await fake.Client.Inputs.GetInputSettingsAsync<ClockSettings>(
            "Clock",
            TestContext.CancellationToken
        );

        Assert.AreEqual(
            "clock_source",
            server.DataOf("CreateInput").GetProperty("inputKind").GetString()
        );
        Assert.AreEqual(
            """{"zone":"Europe/Berlin"}""",
            server.DataOf("CreateInput").GetProperty("inputSettings").GetRawText()
        );
        Assert.AreEqual("UTC", read.Zone);
    }

    private static T Read<T>(string json)
        where T : class, IObsSettings<T> => JsonSerializer.Deserialize(json, T.TypeInfo)!;

    private static string Write<T>(T settings)
        where T : class, IObsSettings<T> => JsonSerializer.Serialize(settings, T.TypeInfo);

    public TestContext TestContext { get; set; }
}

/// <summary>The settings of a plug-in's input.</summary>
internal sealed record ClockSettings : ObsSettings, IObsInputSettings<ClockSettings>
{
    public static string Kind => "clock_source";

    public static JsonTypeInfo<ClockSettings> TypeInfo =>
        ClockSettingsContext.Default.ClockSettings;

    [JsonPropertyName("zone")]
    public string? Zone { get; init; }
}

[JsonSerializable(typeof(ClockSettings))]
internal sealed partial class ClockSettingsContext : JsonSerializerContext;
