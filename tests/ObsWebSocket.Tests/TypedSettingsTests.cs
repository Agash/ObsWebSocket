using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using MessagePack;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;
using ObsWebSocket.Core.Wire;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

// ── Consumer-defined type (NOT registered in the library context) ─────────────
// Represents what a consumer app would define to handle a custom or uncommon source.

internal sealed record TestConsumerSettings(
    [property: JsonPropertyName("custom_key")] string? CustomKey = null,
    [property: JsonPropertyName("custom_count")] int? CustomCount = null
);

[JsonSerializable(typeof(TestConsumerSettings))]
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
)]
internal sealed partial class TestConsumerSettingsJsonContext : JsonSerializerContext;

// ─────────────────────────────────────────────────────────────────────────────

[TestClass]
public sealed class TypedSettingsTests
{
    private static JsonTypeInfo<T> TypeInfoOf<T>()
        where T : class, IObsSettings<T> => T.TypeInfo;

    // ── Section 1: Direct serialization (no client infrastructure) ────────────

    [TestMethod]
    public void BrowserSourceSettings_SerializeToJson_ProducesCorrectKeys()
    {
        JsonTypeInfo<BrowserSourceSettings> typeInfo = TypeInfoOf<BrowserSourceSettings>();
        BrowserSourceSettings settings = new()
        {
            Url = "https://example.com",
            Width = 1920,
            Height = 1080,
            FpsCustom = false,
            Fps = 30,
            Css = "body { margin: 0; }",
            RerouteAudio = true,
            PageAccess = BrowserPageAccess.Full,
            RestartWhenActive = true,
        };

        JsonElement element = JsonSerializer.SerializeToElement(settings, typeInfo);

        Assert.AreEqual("https://example.com", element.GetProperty("url").GetString());
        Assert.AreEqual(1920, element.GetProperty("width").GetInt32());
        Assert.AreEqual(1080, element.GetProperty("height").GetInt32());
        Assert.IsFalse(element.GetProperty("fps_custom").GetBoolean());
        Assert.AreEqual(30, element.GetProperty("fps").GetInt32());
        Assert.AreEqual("body { margin: 0; }", element.GetProperty("css").GetString());
        Assert.IsTrue(element.GetProperty("reroute_audio").GetBoolean());
        Assert.AreEqual(5, element.GetProperty("webpage_control_level").GetInt32());
        Assert.IsTrue(element.GetProperty("restart_when_active").GetBoolean());
    }

    [TestMethod]
    public void BrowserSourceSettings_NullProperties_AreOmittedFromJson()
    {
        JsonTypeInfo<BrowserSourceSettings> typeInfo = TypeInfoOf<BrowserSourceSettings>();
        BrowserSourceSettings settings = new() { Url = "https://example.com" }; // only Url set

        JsonElement element = JsonSerializer.SerializeToElement(settings, typeInfo);

        Assert.AreEqual("https://example.com", element.GetProperty("url").GetString());
        Assert.IsFalse(element.TryGetProperty("width", out _), "Null width should be absent");
        Assert.IsFalse(element.TryGetProperty("height", out _), "Null height should be absent");
        Assert.IsFalse(
            element.TryGetProperty("fps_custom", out _),
            "Null fps_custom should be absent"
        );
        Assert.IsFalse(element.TryGetProperty("css", out _), "Null css should be absent");
        Assert.IsFalse(
            element.TryGetProperty("reroute_audio", out _),
            "Null reroute_audio should be absent"
        );
    }

    [TestMethod]
    public void GainFilterSettings_SerializeToJson_ProducesCorrectKey()
    {
        JsonTypeInfo<GainFilterSettings> typeInfo = TypeInfoOf<GainFilterSettings>();
        GainFilterSettings settings = new() { Db = -6.0 };

        JsonElement element = JsonSerializer.SerializeToElement(settings, typeInfo);

        Assert.AreEqual(-6.0, element.GetProperty("db").GetDouble(), 0.0001d);
        Assert.HasCount(1, element.EnumerateObject(), "Only 'db' key should be present");
    }

    [TestMethod]
    public void ConsumerSettings_ExplicitTypeInfo_SerializesCorrectly()
    {
        JsonTypeInfo<TestConsumerSettings> typeInfo = TestConsumerSettingsJsonContext
            .Default
            .TestConsumerSettings;
        TestConsumerSettings settings = new(CustomKey: "hello", CustomCount: 42);

        JsonElement element = JsonSerializer.SerializeToElement(settings, typeInfo);

        Assert.AreEqual("hello", element.GetProperty("custom_key").GetString());
        Assert.AreEqual(42, element.GetProperty("custom_count").GetInt32());
    }

    [TestMethod]
    public void BrowserSourceSettings_MsgPackRoundtrip_ThroughGetInputSettingsResponse()
    {
        JsonTypeInfo<BrowserSourceSettings> typeInfo = TypeInfoOf<BrowserSourceSettings>();
        BrowserSourceSettings original = new()
        {
            Url = "https://example.com",
            Width = 1920,
            Height = 1080,
            FpsCustom = false,
            Fps = 30,
            RerouteAudio = true,
            PageAccess = BrowserPageAccess.Full,
        };

        JsonElement settingsElement = JsonSerializer.SerializeToElement(original, typeInfo);
        GetInputSettingsResponseData response = new(
            inputKind: "browser_source",
            inputSettings: settingsElement
        );

        byte[] bytes = MessagePackSerializer.Serialize(response, MessagePackWireFormat.Options);
        GetInputSettingsResponseData? roundTripped = new ObsPayload(
            MessagePackWireFormat.Instance,
            bytes
        ).Read<GetInputSettingsResponseData>();

        Assert.IsNotNull(roundTripped);
        Assert.IsTrue(roundTripped.InputSettings.HasValue);

        BrowserSourceSettings? result = roundTripped.InputSettings.Value.Deserialize(typeInfo);
        Assert.IsNotNull(result);
        Assert.AreEqual("https://example.com", result.Url);
        Assert.AreEqual(1920, result.Width);
        Assert.AreEqual(1080, result.Height);
        Assert.IsFalse(result.FpsCustom, "false bool? should survive MsgPack roundtrip");
        Assert.AreEqual(30, result.Fps);
        Assert.IsTrue(result.RerouteAudio);
        Assert.AreEqual(BrowserPageAccess.Full, result.PageAccess);
    }

    [TestMethod]
    public void GainFilterSettings_MsgPackRoundtrip_ThroughGetSourceFilterResponse()
    {
        JsonTypeInfo<GainFilterSettings> typeInfo = TypeInfoOf<GainFilterSettings>();
        GainFilterSettings original = new() { Db = -3.5 };

        JsonElement settingsElement = JsonSerializer.SerializeToElement(original, typeInfo);
        GetSourceFilterResponseData response = new(
            filterEnabled: true,
            filterIndex: 0,
            filterKind: "gain_filter",
            filterSettings: settingsElement
        );

        byte[] bytes = MessagePackSerializer.Serialize(response, MessagePackWireFormat.Options);
        GetSourceFilterResponseData? roundTripped = new ObsPayload(
            MessagePackWireFormat.Instance,
            bytes
        ).Read<GetSourceFilterResponseData>();

        Assert.IsNotNull(roundTripped);
        Assert.IsTrue(roundTripped.FilterSettings.HasValue);

        GainFilterSettings? result = roundTripped.FilterSettings.Value.Deserialize(typeInfo);
        Assert.IsNotNull(result);
        Assert.AreEqual(-3.5, result.Db!.Value, 0.0001d);
    }

    // ── Section 2: The helpers that send and read settings ────────────────────

    private static readonly TestConsumerSettings _own = new(CustomKey: "abc", CustomCount: 99);
    private static readonly JsonTypeInfo<TestConsumerSettings> _ownInfo =
        TestConsumerSettingsJsonContext.Default.TestConsumerSettings;

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    public async Task SettingsHelpers_Sending_WriteTheSettingsOfEitherKindOfType(
        SerializationFormat format
    )
    {
        FakeObsServer server = new FakeObsServer().Returns(
            "CreateInput",
            """{"inputUuid":"u","sceneItemId":7}"""
        );
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            options => options.Format = format,
            cancellationToken: TestContext.CancellationToken
        );
        ObsWebSocketClient client = fake.Client;
        BrowserSourceSettings browser = new() { Url = "https://test.com", Width = 1280 };
        const string OwnJson = """{"custom_key":"abc","custom_count":99}""";
        const string BrowserJson = """{"url":"https://test.com","width":1280}""";

        await client.Inputs.SetInputSettingsAsync(
            "Input",
            browser,
            overlay: true,
            TestContext.CancellationToken
        );
        AssertSent("SetInputSettings", "inputSettings", BrowserJson);
        await client.Inputs.SetInputSettingsAsync(
            "Input",
            _own,
            _ownInfo,
            overlay: true,
            TestContext.CancellationToken
        );
        AssertSent("SetInputSettings", "inputSettings", OwnJson);

        CreateInputResponseData created = await client.Inputs.CreateInputAsync(
            "Scene",
            "New",
            browser,
            cancellationToken: TestContext.CancellationToken
        );
        Assert.AreEqual(7, created.SceneItemId);
        AssertSent("CreateInput", "inputSettings", BrowserJson);
        _ = await client.Inputs.CreateInputAsync(
            "Scene",
            "Own",
            "custom",
            _own,
            _ownInfo,
            cancellationToken: TestContext.CancellationToken
        );
        AssertSent("CreateInput", "inputSettings", OwnJson);

        GainFilterSettings gain = new() { Db = -12.5 };
        await client.Filters.SetSourceFilterSettingsAsync(
            "Source",
            "Gain",
            gain,
            overlay: true,
            TestContext.CancellationToken
        );
        AssertSent("SetSourceFilterSettings", "filterSettings", """{"db":-12.5}""");
        await client.Filters.SetSourceFilterSettingsAsync(
            "Source",
            "Own",
            _own,
            _ownInfo,
            overlay: true,
            TestContext.CancellationToken
        );
        AssertSent("SetSourceFilterSettings", "filterSettings", OwnJson);
        await client.Filters.CreateSourceFilterAsync(
            "Source",
            "Gain",
            gain,
            TestContext.CancellationToken
        );
        AssertSent("CreateSourceFilter", "filterSettings", """{"db":-12.5}""");
        await client.Filters.CreateSourceFilterAsync(
            "Source",
            "Own",
            "own",
            _own,
            _ownInfo,
            TestContext.CancellationToken
        );
        AssertSent("CreateSourceFilter", "filterSettings", OwnJson);

        void AssertSent(string request, string field, string expected) =>
            Assert.AreEqual(expected, server.DataOf(request).GetProperty(field).GetRawText());
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    public async Task SettingsHelpers_Reading_ReturnEitherKindOfType(SerializationFormat format)
    {
        const string Settings =
            """{"url":"https://obs.test","db":-6.5,"custom_key":"abc","custom_count":99}""";
        FakeObsServer server = new FakeObsServer()
            .Returns("GetInputSettings", $$"""{"inputKind":"any","inputSettings":{{Settings}}}""")
            .Returns(
                "GetSourceFilter",
                $$"""{"filterEnabled":true,"filterIndex":0,"filterKind":"any","filterSettings":{{Settings}}}"""
            );
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            options => options.Format = format,
            cancellationToken: TestContext.CancellationToken
        );
        ObsWebSocketClient client = fake.Client;

        BrowserSourceSettings browser =
            await client.Inputs.GetInputSettingsAsync<BrowserSourceSettings>(
                "Input",
                TestContext.CancellationToken
            );
        Assert.AreEqual("https://obs.test", browser.Url);
        Assert.IsNull(browser.FpsCustom);
        Assert.AreEqual(
            _own,
            await client.Inputs.GetInputSettingsAsync(
                "Input",
                _ownInfo,
                TestContext.CancellationToken
            )
        );

        GainFilterSettings gain =
            await client.Filters.GetSourceFilterSettingsAsync<GainFilterSettings>(
                "Source",
                "Gain",
                TestContext.CancellationToken
            );
        Assert.AreEqual(-6.5, gain.Db);
        Assert.AreEqual(
            _own,
            await client.Filters.GetSourceFilterSettingsAsync(
                "Source",
                "Own",
                _ownInfo,
                TestContext.CancellationToken
            )
        );
    }

    public TestContext TestContext { get; set; }
}
