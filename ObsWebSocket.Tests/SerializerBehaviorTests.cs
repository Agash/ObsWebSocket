using System.Buffers;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using MessagePack;
using Microsoft.Extensions.Logging.Abstractions;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Events;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Serialization;

namespace ObsWebSocket.Tests;

[TestClass]
public class SerializerBehaviorTests
{
    private static JsonMessageSerializer CreateJsonSerializer() =>
        new(NullLogger<JsonMessageSerializer>.Instance);

    private static MsgPackMessageSerializer CreateMsgPackSerializer() =>
        new(NullLogger<MsgPackMessageSerializer>.Instance);

    [TestMethod]
    public void JsonSerializer_ConsumerType_WithMetadata_Deserializes()
    {
        JsonElement payload = JsonDocument
            .Parse("""{"answer":42,"label":"forty two"}""")
            .RootElement.Clone();

        ConsumerResponse? result = CreateJsonSerializer()
            .DeserializePayload(payload, ConsumerContext.Default.ConsumerResponse);

        Assert.IsNotNull(result);
        Assert.AreEqual(42, result.Answer);
        Assert.AreEqual("forty two", result.Label);
    }

    [TestMethod]
    public void JsonSerializer_ConsumerType_WithoutMetadata_Throws()
    {
        JsonElement payload = JsonDocument
            .Parse("""{"answer":42,"label":"forty two"}""")
            .RootElement.Clone();

        _ = Assert.ThrowsExactly<ObsWebSocketSerializationException>(() =>
            CreateJsonSerializer().DeserializePayload<ConsumerResponse>(payload)
        );
    }

    [TestMethod]
    public void JsonSerializer_DeserializePayload_SceneStubExtensionData_IsAvailable()
    {
        JsonElement payload = JsonDocument
            .Parse(
                """
                {
                  "scenes": [
                    {
                      "sceneIndex": 0,
                      "sceneName": "Scene A",
                      "sceneUuid": "uuid-a",
                      "extraField": {
                        "nestedName": "Nested Value",
                        "enabled": true,
                        "numbers": [1, 2, 3]
                      },
                      "extraArray": [
                        { "id": "a", "value": 10 },
                        { "id": "b", "value": 20 }
                      ]
                    }
                  ]
                }
                """
            )
            .RootElement.Clone();

        SceneListChangedPayload? result = CreateJsonSerializer()
            .DeserializePayload<SceneListChangedPayload>(payload);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.Scenes);
        Assert.AreEqual(1, result.Scenes.Count);
        Dictionary<string, JsonElement>? extensionData = result.Scenes[0].ExtensionData;
        Assert.IsNotNull(extensionData);
        Assert.IsTrue(extensionData.ContainsKey("extraField"));
        Assert.IsTrue(extensionData.ContainsKey("extraArray"));

        JsonElement extraField = extensionData["extraField"];
        Assert.AreEqual(JsonValueKind.Object, extraField.ValueKind);
        Assert.AreEqual("Nested Value", extraField.GetProperty("nestedName").GetString());
        Assert.IsTrue(extraField.GetProperty("enabled").GetBoolean());

        JsonElement numbers = extraField.GetProperty("numbers");
        Assert.AreEqual(JsonValueKind.Array, numbers.ValueKind);
        Assert.AreEqual(3, numbers.GetArrayLength());
        Assert.AreEqual(1, numbers[0].GetInt32());
        Assert.AreEqual(2, numbers[1].GetInt32());
        Assert.AreEqual(3, numbers[2].GetInt32());

        JsonElement extraArray = extensionData["extraArray"];
        Assert.AreEqual(JsonValueKind.Array, extraArray.ValueKind);
        Assert.AreEqual(2, extraArray.GetArrayLength());
        Assert.AreEqual("a", extraArray[0].GetProperty("id").GetString());
        Assert.AreEqual(10, extraArray[0].GetProperty("value").GetInt32());
        Assert.AreEqual("b", extraArray[1].GetProperty("id").GetString());
        Assert.AreEqual(20, extraArray[1].GetProperty("value").GetInt32());
    }

    [TestMethod]
    public void MsgPackSerializer_DeserializePayload_WithComplexSceneStubBytes_DeserializesValues()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        byte[] payloadBytes = BuildSceneListChangedPayloadBytes();

        SceneListChangedPayload? payload = serializer.DeserializePayload<SceneListChangedPayload>(
            new ReadOnlyMemory<byte>(payloadBytes)
        );

        Assert.IsNotNull(payload);
        List<Core.Protocol.Common.SceneStub>? scenes = payload.Scenes;
        Assert.IsNotNull(scenes);
        Assert.AreEqual(1, scenes.Count);
        Assert.AreEqual(1, scenes[0].SceneIndex);
        Assert.AreEqual("IntegrationScene", scenes[0].SceneName);
        Assert.AreEqual("scene-uuid-1", scenes[0].SceneUuid);
        Dictionary<string, JsonElement>? extensionData = scenes[0].ExtensionData;
        Assert.IsNotNull(extensionData);
        Assert.AreEqual("extension-data-like-field", extensionData["extraTag"].GetString());
    }

    [TestMethod]
    public void MsgPackSerializer_DeserializePayload_WithComplexFilterBytes_DeserializesValues()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        byte[] payloadBytes = BuildSourceFilterListPayloadBytes();

        GetSourceFilterListResponseData? payload =
            serializer.DeserializePayload<GetSourceFilterListResponseData>(
                new ReadOnlyMemory<byte>(payloadBytes)
            );

        Assert.IsNotNull(payload);
        List<Core.Protocol.Common.FilterStub>? filters = payload.Filters;
        Assert.IsNotNull(filters);
        Assert.AreEqual(1, filters.Count);
        Assert.AreEqual("Color Correction", filters[0].FilterName);
        Assert.AreEqual("color_filter_v2", filters[0].FilterKind);
        Assert.AreEqual(0, filters[0].FilterIndex);
        Assert.IsTrue(filters[0].FilterEnabled);
        Assert.IsTrue(filters[0].FilterSettings.HasValue);
        JsonElement filterSettings = filters[0].FilterSettings.GetValueOrDefault();
        Assert.AreEqual(0.8d, filterSettings.GetProperty("opacity").GetDouble(), 0.0001d);
        Assert.AreEqual(1.2d, filterSettings.GetProperty("gamma").GetDouble(), 0.0001d);
        Dictionary<string, JsonElement>? extensionData = filters[0].ExtensionData;
        Assert.IsNotNull(extensionData);
        Assert.AreEqual("present", extensionData["customExtensionField"].GetString());
        JsonElement listExtension = extensionData["listExtension"];
        Assert.AreEqual(JsonValueKind.Array, listExtension.ValueKind);
        Assert.AreEqual(2, listExtension.GetArrayLength());
        Assert.AreEqual("a", listExtension[0].GetString());
        Assert.AreEqual("b", listExtension[1].GetString());
    }

    [TestMethod]
    public void MsgPackSerializer_DeserializeValuePayload_WithIntBytes_DeserializesValue()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        byte[] bytes = MessagePack.MessagePackSerializer.Serialize(42);
        int? payload = serializer.DeserializeValuePayload<int>(new ReadOnlyMemory<byte>(bytes));

        Assert.IsTrue(payload.HasValue);
        Assert.AreEqual(42, payload.Value);
    }

    [TestMethod]
    public async Task JsonSerializer_SerializeAsync_RequestPayloadWithTypedRequestData_ContainsExpectedShape()
    {
        JsonMessageSerializer serializer = CreateJsonSerializer();
        JsonElement requestData = JsonDocument
            .Parse(
                """
                {
                  "filterName": "Color Correction",
                  "filterSettings": {
                    "opacity": 0.75,
                    "gamma": 1.20,
                    "advanced": { "lift": 0.1 }
                  },
                  "overlay": true
                }
                """
            )
            .RootElement.Clone();

        OutgoingMessage<RequestPayload> message = new(
            WebSocketOpCode.Request,
            new RequestPayload("SetSourceFilterSettings", "req-99", requestData)
        );

        byte[] bytes = await serializer.SerializeAsync(message);
        using JsonDocument doc = JsonDocument.Parse(bytes);
        JsonElement root = doc.RootElement;
        Assert.AreEqual((int)WebSocketOpCode.Request, root.GetProperty("op").GetInt32());
        JsonElement d = root.GetProperty("d");
        Assert.AreEqual("SetSourceFilterSettings", d.GetProperty("requestType").GetString());
        Assert.AreEqual("req-99", d.GetProperty("requestId").GetString());
        JsonElement payload = d.GetProperty("requestData");
        Assert.AreEqual("Color Correction", payload.GetProperty("filterName").GetString());
        Assert.IsTrue(payload.GetProperty("overlay").GetBoolean());
        Assert.AreEqual(
            0.75d,
            payload.GetProperty("filterSettings").GetProperty("opacity").GetDouble(),
            0.0001d
        );
    }

    [TestMethod]
    public void JsonSerializer_DeserializePayload_NestedTypeRequestData_DeserializesModifiers()
    {
        JsonMessageSerializer serializer = CreateJsonSerializer();
        JsonElement payload = JsonDocument
            .Parse(
                """
                {
                  "keyId": "OBS_KEY_A",
                  "keyModifiers": {
                    "alt": true,
                    "command": false,
                    "control": true,
                    "shift": false
                  }
                }
                """
            )
            .RootElement.Clone();

        TriggerHotkeyByKeySequenceRequestData? data =
            serializer.DeserializePayload<TriggerHotkeyByKeySequenceRequestData>(payload);

        Assert.IsNotNull(data);
        Assert.AreEqual("OBS_KEY_A", data.KeyId);
        Assert.IsNotNull(data.KeyModifiers);
        Assert.IsTrue(data.KeyModifiers.Alt);
        Assert.IsFalse(data.KeyModifiers.Command);
        Assert.IsTrue(data.KeyModifiers.Control);
        Assert.IsFalse(data.KeyModifiers.Shift);
    }

    [TestMethod]
    public void JsonSerializer_DeserializePayload_InvalidGeneratedShape_Throws()
    {
        JsonMessageSerializer serializer = CreateJsonSerializer();
        JsonElement payload = JsonDocument
            .Parse(
                """
                {
                  "sceneName": 12345
                }
                """
            )
            .RootElement.Clone();

        ObsWebSocketSerializationException ex =
            Assert.ThrowsExactly<ObsWebSocketSerializationException>(() =>
                serializer.DeserializePayload<CreateSceneRequestData>(payload)
            );

        StringAssert.Contains(ex.Message, nameof(CreateSceneRequestData));
        Assert.IsNotNull(ex.InnerException);
    }

    [TestMethod]
    public void JsonSerializer_TryDeserializePayload_InvalidGeneratedShape_ReturnsFalse()
    {
        JsonMessageSerializer serializer = CreateJsonSerializer();
        JsonElement payload = JsonDocument
            .Parse(
                """
                {
                  "sceneName": 12345
                }
                """
            )
            .RootElement.Clone();

        bool read = serializer.TryDeserializePayload(payload, out CreateSceneRequestData? data);

        Assert.IsFalse(read);
        Assert.IsNull(data);
    }

    [TestMethod]
    public async Task MsgPackSerializer_DeserializeAsync_WithEmptyStream_ReturnsNull()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        await using MemoryStream stream = new([]);
        object? envelope = await serializer.DeserializeAsync(stream);

        Assert.IsNull(envelope);
    }

    [TestMethod]
    public async Task MsgPackSerializer_DeserializeAsync_IncomingMapPayload_CapturesRawDBytes()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        byte[] bytes = BuildIncomingHelloEnvelopeBytes();
        await using MemoryStream stream = new(bytes);

        object? envelope = await serializer.DeserializeAsync(stream);

        _ = Assert.IsInstanceOfType<IncomingMessage<ReadOnlyMemory<byte>>>(envelope);
        IncomingMessage<ReadOnlyMemory<byte>> incoming =
            (IncomingMessage<ReadOnlyMemory<byte>>)envelope;
        Assert.AreEqual(WebSocketOpCode.Hello, incoming.Op);
        Assert.IsTrue(incoming.D.Length > 0);

        HelloPayload? hello = serializer.DeserializePayload<HelloPayload>(incoming.D);
        Assert.IsNotNull(hello);
        Assert.AreEqual("5.0.0", hello.ObsWebSocketVersion);
        Assert.AreEqual(1, hello.RpcVersion);
    }

    [TestMethod]
    public async Task MsgPackSerializer_DeserializeAsync_WithUnreadableStream_ThrowsArgumentException()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        await using UnreadableMemoryStream stream = new([]);

        try
        {
            _ = await serializer.DeserializeAsync(stream);
            Assert.Fail("Expected ArgumentException for unreadable stream.");
        }
        catch (ArgumentException)
        {
            // Expected.
        }
    }

    [TestMethod]
    public async Task MsgPackSerializer_SerializeAsync_KnownGeneratedPayload_ReturnsBytes()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        OutgoingMessage<RequestPayload> message = new(
            WebSocketOpCode.Request,
            new RequestPayload("GetVersion", "req-1", null)
        );

        byte[] bytes = await serializer.SerializeAsync(message);
        Assert.IsTrue(bytes.Length > 0);
    }

    [TestMethod]
    public async Task MsgPackSerializer_SerializeAsync_WithJsonElementRequestData_RoundTripsThroughDeserializer()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        JsonElement settings = JsonDocument
            .Parse(
                """
                {
                  "sceneName": "Scene A",
                  "filterSettings": {
                    "opacity": 0.33
                  }
                }
                """
            )
            .RootElement.Clone();

        OutgoingMessage<RequestPayload> message = new(
            WebSocketOpCode.Request,
            new RequestPayload("SetSourceFilterSettings", "req-55", settings)
        );

        byte[] bytes = await serializer.SerializeAsync(message);
        byte[] dRaw = ExtractDFieldRawBytes(bytes);
        RequestPayload? requestPayload = serializer.DeserializePayload<RequestPayload>(
            new ReadOnlyMemory<byte>(dRaw)
        );
        Assert.IsNotNull(requestPayload);
        Assert.AreEqual("SetSourceFilterSettings", requestPayload.RequestType);
        Assert.AreEqual("req-55", requestPayload.RequestId);
        Assert.IsTrue(requestPayload.RequestData.HasValue);
        Assert.AreEqual(
            "Scene A",
            requestPayload.RequestData.Value.GetProperty("sceneName").GetString()
        );
        Assert.AreEqual(
            0.33d,
            requestPayload
                .RequestData.Value.GetProperty("filterSettings")
                .GetProperty("opacity")
                .GetDouble(),
            0.0001d
        );
    }

    [TestMethod]
    public void MsgPackSerializer_DeserializePayload_NestedType_FromBytes()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        byte[] bytes = BuildTriggerHotkeyNestedPayloadBytes();

        TriggerHotkeyByKeySequenceRequestData? payload =
            serializer.DeserializePayload<TriggerHotkeyByKeySequenceRequestData>(
                new ReadOnlyMemory<byte>(bytes)
            );

        Assert.IsNotNull(payload);
        Assert.AreEqual("OBS_KEY_B", payload.KeyId);
        Assert.IsNotNull(payload.KeyModifiers);
        Assert.IsTrue(payload.KeyModifiers.Alt);
        Assert.IsTrue(payload.KeyModifiers.Control);
        Assert.IsFalse(payload.KeyModifiers.Command);
        Assert.IsFalse(payload.KeyModifiers.Shift);
    }

    [TestMethod]
    public void MsgPackSerializer_DeserializePayload_SceneItemList_WithTransformAndExtensionData()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        byte[] bytes = BuildSceneItemListPayloadBytes();

        GetSceneItemListResponseData? payload =
            serializer.DeserializePayload<GetSceneItemListResponseData>(
                new ReadOnlyMemory<byte>(bytes)
            );

        Assert.IsNotNull(payload);
        List<Core.Protocol.Common.SceneItemStub>? sceneItems = payload.SceneItems;
        Assert.IsNotNull(sceneItems);
        Assert.AreEqual(1, sceneItems.Count);
        Assert.AreEqual(42, sceneItems[0].SceneItemId);
        Assert.AreEqual("Camera", sceneItems[0].SourceName);
        Core.Protocol.Common.SceneItemTransformStub? transform = sceneItems[0].SceneItemTransform;
        Assert.IsNotNull(transform);
        Assert.AreNotEqual(0, transform.Width);
        Assert.AreEqual(1920d, transform.Width, 0.001d);
        Dictionary<string, JsonElement>? extensionData = sceneItems[0].ExtensionData;
        Assert.IsNotNull(extensionData);
        Assert.AreEqual("group-A", extensionData["customGroup"].GetString());
    }

    [TestMethod]
    public void MsgPackSerializer_DeserializePayload_InvalidGeneratedShape_Throws()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        byte[] bytes = BuildInvalidFilterListPayloadBytes();

        ObsWebSocketSerializationException ex =
            Assert.ThrowsExactly<ObsWebSocketSerializationException>(() =>
                serializer.DeserializePayload<GetSourceFilterListResponseData>(
                    new ReadOnlyMemory<byte>(bytes)
                )
            );

        StringAssert.Contains(ex.Message, nameof(GetSourceFilterListResponseData));
        Assert.IsNotNull(ex.InnerException);
    }

    [TestMethod]
    public void MsgPackSerializer_TryDeserializePayload_InvalidGeneratedShape_ReturnsFalse()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        byte[] bytes = BuildInvalidFilterListPayloadBytes();

        bool read = serializer.TryDeserializePayload(
            new ReadOnlyMemory<byte>(bytes),
            out GetSourceFilterListResponseData? payload
        );

        Assert.IsFalse(read);
        Assert.IsNull(payload);
    }

    /// <summary>
    /// The failure this split exists for: a payload with no registered formatter used to come back
    /// as null, and the caller was told OBS had returned nothing.
    /// </summary>
    [TestMethod]
    public void MsgPackSerializer_DeserializePayload_UnregisteredFormatter_ThrowsNamingTheType()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        byte[] bytes = MessagePack.MessagePackSerializer.Serialize(new Dictionary<string, int>());

        ObsWebSocketSerializationException ex =
            Assert.ThrowsExactly<ObsWebSocketSerializationException>(() =>
                serializer.DeserializePayload<UnmodelledPayload>(new ReadOnlyMemory<byte>(bytes))
            );

        StringAssert.Contains(ex.Message, nameof(UnmodelledPayload));
    }

    private sealed class UnmodelledPayload
    {
        public string? Whatever { get; set; }
    }

    [TestMethod]
    public void MsgPackSerializer_SerializeThenDeserialize_FilterPayload_RoundTripsWithValues()
    {
        MsgPackMessageSerializer serializer = CreateMsgPackSerializer();
        GetSourceFilterListResponseData payload = new([
            new Core.Protocol.Common.FilterStub
            {
                FilterName = "Color Correction",
                FilterKind = "color_filter_v2",
                FilterIndex = 0,
                FilterEnabled = true,
            },
            new Core.Protocol.Common.FilterStub
            {
                FilterName = "Limiter",
                FilterKind = "limiter_filter_v2",
                FilterIndex = 1,
                FilterEnabled = false,
            },
        ]);

        byte[] bytes = MessagePack.MessagePackSerializer.Serialize(payload);
        GetSourceFilterListResponseData? roundTrip =
            serializer.DeserializePayload<GetSourceFilterListResponseData>(
                new ReadOnlyMemory<byte>(bytes)
            );

        Assert.IsNotNull(roundTrip);
        Assert.IsNotNull(roundTrip.Filters);
        Assert.AreEqual(2, roundTrip.Filters.Count);

        Assert.AreEqual("Color Correction", roundTrip.Filters[0].FilterName);
        Assert.AreEqual("color_filter_v2", roundTrip.Filters[0].FilterKind);
        Assert.AreEqual(0, roundTrip.Filters[0].FilterIndex);
        Assert.IsTrue(roundTrip.Filters[0].FilterEnabled);
        Assert.IsFalse(roundTrip.Filters[0].FilterSettings.HasValue);

        Assert.AreEqual("Limiter", roundTrip.Filters[1].FilterName);
        Assert.AreEqual("limiter_filter_v2", roundTrip.Filters[1].FilterKind);
        Assert.AreEqual(1, roundTrip.Filters[1].FilterIndex);
        Assert.IsFalse(roundTrip.Filters[1].FilterEnabled);
        Assert.IsFalse(roundTrip.Filters[1].FilterSettings.HasValue);
    }

    [TestMethod]
    public void MsgPackFormatters_ProtocolTypes_AllCovered()
    {
        Type[] allTypes = typeof(ObsWebSocketClient).Assembly.GetTypes();
        List<Type> requiredTypes = [];

        requiredTypes.AddRange(
            allTypes.Where(static t =>
                t is { IsClass: true, IsAbstract: false }
                && t.Namespace == "ObsWebSocket.Core.Protocol.Requests"
                && t.Name.EndsWith("RequestData", StringComparison.Ordinal)
            )
        );

        requiredTypes.AddRange(
            allTypes.Where(static t =>
                t is { IsClass: true, IsAbstract: false }
                && t.Namespace == "ObsWebSocket.Core.Protocol.Responses"
                && t.Name.EndsWith("ResponseData", StringComparison.Ordinal)
            )
        );

        requiredTypes.AddRange(
            allTypes.Where(static t =>
                t is { IsClass: true, IsAbstract: false }
                && t.Namespace == "ObsWebSocket.Core.Protocol.Events"
                && t.Name.EndsWith("Payload", StringComparison.Ordinal)
            )
        );

        requiredTypes.AddRange(
            allTypes.Where(static t =>
                t is { IsClass: true, IsAbstract: false }
                && t.Namespace == "ObsWebSocket.Core.Protocol.Common.NestedTypes"
            )
        );

        requiredTypes.Add(typeof(HelloPayload));
        requiredTypes.Add(typeof(AuthenticationData));
        requiredTypes.Add(typeof(IdentifyPayload));
        requiredTypes.Add(typeof(IdentifiedPayload));
        requiredTypes.Add(typeof(ReidentifyPayload));
        requiredTypes.Add(typeof(RequestPayload));
        requiredTypes.Add(typeof(RequestBatchPayload));
        requiredTypes.Add(typeof(ObsWebSocket.Core.Protocol.RequestStatus));

        List<string> missing = [];
        foreach (Type type in requiredTypes.Distinct())
        {
            if (!FormatterCoverageTests.Serves(type))
            {
                missing.Add(type.FullName ?? type.Name);
            }
        }

        if (missing.Count > 0)
        {
            Assert.Fail(
                $"No MessagePack formatter for: {string.Join(", ", missing.OrderBy(static s => s, StringComparer.Ordinal))}"
            );
        }
    }

    private static byte[] BuildSceneListChangedPayloadBytes()
    {
        using MessagePackWriter writer = new();

        writer.WriteMapHeader(1);
        writer.WriteString("scenes");
        writer.WriteArrayHeader(1);
        writer.WriteMapHeader(4);
        writer.WriteString("sceneIndex");
        writer.WriteInt32(1);
        writer.WriteString("sceneName");
        writer.WriteString("IntegrationScene");
        writer.WriteString("sceneUuid");
        writer.WriteString("scene-uuid-1");
        writer.WriteString("extraTag");
        writer.WriteString("extension-data-like-field");
        return writer.ToArray();
    }

    private static byte[] ExtractDFieldRawBytes(byte[] messageBytes)
    {
        using MessagePackReader reader = new(messageBytes.AsSpan());
        int count = reader.ReadMapHeader();
        for (int i = 0; i < count; i++)
        {
            string key = reader.ReadString()!;
            if (key == "d")
            {
                ReadOnlyMemory<byte> raw = reader.ReadRaw();
                return raw.ToArray();
            }

            reader.Skip();
        }

        Assert.Fail("MessagePack payload did not contain 'd' field.");
        return [];
    }

    private static byte[] BuildTriggerHotkeyNestedPayloadBytes()
    {
        using MessagePackWriter writer = new();

        writer.WriteMapHeader(2);
        writer.WriteString("keyId");
        writer.WriteString("OBS_KEY_B");
        writer.WriteString("keyModifiers");
        writer.WriteMapHeader(4);
        writer.WriteString("alt");
        writer.WriteBoolean(true);
        writer.WriteString("command");
        writer.WriteBoolean(false);
        writer.WriteString("control");
        writer.WriteBoolean(true);
        writer.WriteString("shift");
        writer.WriteBoolean(false);
        return writer.ToArray();
    }

    /// <summary>
    /// Writes a scene item transform with every field OBS sends. The stub names them required, so
    /// a partial map is no longer a payload OBS would produce.
    /// </summary>
    private static byte[] Transform(double width, double height)
    {
        using MessagePackWriter writer = new();
        writer.WriteMapHeader(19);
        writer.WriteString("alignment");
        writer.WriteInt32(5);
        writer.WriteString("boundsAlignment");
        writer.WriteInt32(0);
        writer.WriteString("boundsHeight");
        writer.WriteDouble(0d);
        writer.WriteString("boundsType");
        writer.WriteString("OBS_BOUNDS_NONE");
        writer.WriteString("boundsWidth");
        writer.WriteDouble(0d);
        writer.WriteString("cropBottom");
        writer.WriteInt32(0);
        writer.WriteString("cropLeft");
        writer.WriteInt32(0);
        writer.WriteString("cropRight");
        writer.WriteInt32(0);
        writer.WriteString("cropToBounds");
        writer.WriteBoolean(false);
        writer.WriteString("cropTop");
        writer.WriteInt32(0);
        writer.WriteString("height");
        writer.WriteDouble(height);
        writer.WriteString("positionX");
        writer.WriteDouble(0d);
        writer.WriteString("positionY");
        writer.WriteDouble(0d);
        writer.WriteString("rotation");
        writer.WriteDouble(0d);
        writer.WriteString("scaleX");
        writer.WriteDouble(1d);
        writer.WriteString("scaleY");
        writer.WriteDouble(1d);
        writer.WriteString("sourceHeight");
        writer.WriteDouble(height);
        writer.WriteString("sourceWidth");
        writer.WriteDouble(width);
        writer.WriteString("width");
        writer.WriteDouble(width);

        return writer.ToArray();
    }

    private static byte[] BuildSceneItemListPayloadBytes()
    {
        using MessagePackWriter writer = new();

        writer.WriteMapHeader(1);
        writer.WriteString("sceneItems");
        writer.WriteArrayHeader(1);
        writer.WriteMapHeader(9);
        writer.WriteString("sceneItemId");
        writer.WriteInt32(42);
        writer.WriteString("sceneItemIndex");
        writer.WriteInt32(0);
        writer.WriteString("sourceName");
        writer.WriteString("Camera");
        writer.WriteString("sourceUuid");
        writer.WriteString("11111111-2222-3333-4444-555555555555");
        writer.WriteString("sceneItemEnabled");
        writer.WriteBoolean(true);
        writer.WriteString("sceneItemLocked");
        writer.WriteBoolean(false);
        writer.WriteString("sceneItemTransform");
        writer.WriteRaw(Transform(1920d, 1080d));
        writer.WriteString("customGroup");
        writer.WriteString("group-A");
        writer.WriteString("customArray");
        writer.WriteArrayHeader(2);
        writer.WriteString("x");
        writer.WriteString("y");
        return writer.ToArray();
    }

    private static byte[] BuildInvalidFilterListPayloadBytes()
    {
        using MessagePackWriter writer = new();

        writer.WriteMapHeader(1);
        writer.WriteString("filters");
        writer.WriteArrayHeader(1);
        writer.WriteMapHeader(4);
        writer.WriteString("filterName");
        writer.WriteString("Broken Filter");
        writer.WriteString("filterKind");
        writer.WriteString("color_filter_v2");
        writer.WriteString("filterIndex");
        writer.WriteString("not-a-number");
        writer.WriteString("filterEnabled");
        writer.WriteBoolean(true);
        return writer.ToArray();
    }

    private static byte[] BuildIncomingHelloEnvelopeBytes()
    {
        using MessagePackWriter writer = new();

        writer.WriteMapHeader(2);
        writer.WriteString("op");
        writer.WriteInt32((int)WebSocketOpCode.Hello);
        writer.WriteString("d");
        writer.WriteMapHeader(2);
        writer.WriteString("obsWebSocketVersion");
        writer.WriteString("5.0.0");
        writer.WriteString("rpcVersion");
        writer.WriteInt32(1);
        return writer.ToArray();
    }

    private static byte[] BuildSourceFilterListPayloadBytes()
    {
        using MessagePackWriter writer = new();

        writer.WriteMapHeader(1);
        writer.WriteString("filters");
        writer.WriteArrayHeader(1);
        writer.WriteMapHeader(7);
        writer.WriteString("filterName");
        writer.WriteString("Color Correction");
        writer.WriteString("filterKind");
        writer.WriteString("color_filter_v2");
        writer.WriteString("filterIndex");
        writer.WriteInt32(0);
        writer.WriteString("filterEnabled");
        writer.WriteBoolean(true);
        writer.WriteString("filterSettings");
        writer.WriteMapHeader(2);
        writer.WriteString("opacity");
        writer.WriteDouble(0.8);
        writer.WriteString("gamma");
        writer.WriteDouble(1.2);
        writer.WriteString("customExtensionField");
        writer.WriteString("present");
        writer.WriteString("listExtension");
        writer.WriteArrayHeader(2);
        writer.WriteString("a");
        writer.WriteString("b");
        return writer.ToArray();
    }

    private sealed class UnreadableMemoryStream(byte[] buffer) : MemoryStream(buffer)
    {
        public override bool CanRead => false;
    }
}

/// <summary>A response type this library does not generate, standing in for a consumer's own.</summary>
internal sealed record ConsumerResponse(int Answer, string Label);

// The consumer's own context carries its own naming policy, which is what governs the read.
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ConsumerResponse))]
internal sealed partial class ConsumerContext : JsonSerializerContext;
