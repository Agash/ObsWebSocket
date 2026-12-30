using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>
/// Every event the protocol defines reaches its public event through the real receive path. The
/// receive loop drops what it cannot place, so an event missing from dispatch would otherwise go
/// unnoticed.
/// </summary>
[TestClass]
public sealed class EventDispatchCoverageTests
{
    private const int TestTimeout = 30_000;

    private static readonly JsonElement[] _events = ReadEvents();

    /// <summary>String fields the client reads as enums, so a placeholder would not parse.</summary>
    private static readonly Dictionary<string, string> _enumSamples = new(StringComparer.Ordinal)
    {
        ["outputState"] = "OBS_WEBSOCKET_OUTPUT_STARTED",
        ["mediaAction"] = "OBS_WEBSOCKET_MEDIA_INPUT_ACTION_PLAY",
        ["monitorType"] = "OBS_MONITORING_TYPE_NONE",
    };

    /// <summary>Object fields the client models as a typed record with required members.</summary>
    private static readonly Dictionary<string, string> _objectSamples = new(StringComparer.Ordinal)
    {
        ["sceneItemTransform"] =
            """{"positionX":0,"positionY":0,"rotation":0,"scaleX":1,"scaleY":1,"width":0,"height":0,"sourceWidth":0,"sourceHeight":0,"alignment":5,"boundsType":"OBS_BOUNDS_NONE","boundsAlignment":0,"boundsWidth":0,"boundsHeight":0,"cropLeft":0,"cropTop":0,"cropRight":0,"cropBottom":0}""",
    };

    public static IEnumerable<string> EventTypes => _events.Select(e => e.Text("eventType"));

    public TestContext TestContext { get; set; }

    [TestMethod]
    public void Protocol_Loaded_DefinesEvents() => Assert.IsGreaterThan(50, _events.Length);

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(EventTypes))]
    public async Task EventDispatch_EveryProtocolEvent_RaisesPublicEvent(string eventType)
    {
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            new FakeObsServer(),
            cancellationToken: TestContext.CancellationToken
        );

        (EventInfo publicEvent, Type handlerType) = PublicEvent(eventType);
        Type argsType = handlerType.GetGenericArguments()[0];
        // ! Capture is a method of this class.
        MethodInfo capture = typeof(EventDispatchCoverageTests).GetMethod(
            nameof(Capture),
            BindingFlags.NonPublic | BindingFlags.Static
        )!;

        TaskCompletionSource<object> raised = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        var handler = Delegate.CreateDelegate(
            handlerType,
            raised,
            capture.MakeGenericMethod(argsType)
        );
        publicEvent.AddEventHandler(fake.Client, handler);

        fake.Server.RaiseEvent(eventType, SamplePayload(eventType).ToJsonString());

        object args = await raised.Task.WaitAsync(
            TimeSpan.FromSeconds(10),
            TimeProvider.System,
            TestContext.CancellationToken
        );
        Assert.IsInstanceOfType(args, argsType);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(EventTypes))]
    public async Task EventReceived_EveryProtocolEvent_CarriesTypedArgsAndWireJson(string eventType)
    {
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            new FakeObsServer(),
            cancellationToken: TestContext.CancellationToken
        );

        TaskCompletionSource<ObsEventReceivedEventArgs> raised = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        fake.Client.EventReceived += (_, e) =>
        {
            if (e.EventType == eventType)
            {
                _ = raised.TrySetResult(e);
            }
        };

        JsonObject sample = SamplePayload(eventType);
        fake.Server.RaiseEvent(eventType, sample.ToJsonString());

        ObsEventReceivedEventArgs received = await raised.Task.WaitAsync(
            TimeSpan.FromSeconds(10),
            TimeProvider.System,
            TestContext.CancellationToken
        );
        Assert.IsInstanceOfType(
            received.EventArgs,
            PublicEvent(eventType).HandlerType.GetGenericArguments()[0]
        );

        // CustomEvent relays the broadcast object as its data; every other event's JSON names
        // the fields the protocol lists, as OBS sent them.
        var json = received.EventArgs.ToJsonElement();
        Assert.AreEqual(JsonValueKind.Object, json.ValueKind);
        if (eventType != "CustomEvent")
        {
            foreach ((string field, JsonNode? _) in sample)
            {
                Assert.IsTrue(
                    json.TryGetProperty(field, out _),
                    $"{eventType} JSON lacks {field}."
                );
            }
        }
    }

    private static (EventInfo Event, Type HandlerType) PublicEvent(string eventType) =>
        typeof(ObsWebSocketClient).GetEvent(eventType)
            is { EventHandlerType: { } handlerType } found
            ? (found, handlerType)
            : throw new AssertFailedException($"No public event is declared for {eventType}.");

    [SuppressMessage(
        "Naming",
        "SA1313",
        Justification = "The sender, which every event handler gets and this one ignores."
    )]
    private static void Capture<TArgs>(TaskCompletionSource<object> raised, object? _, TArgs e)
        where TArgs : notnull => raised.TrySetResult(e);

    /// <summary>Builds an event payload that satisfies every field the protocol lists.</summary>
    private static JsonObject SamplePayload(string eventType)
    {
        JsonElement definition = _events.Single(e =>
            e.GetProperty("eventType").GetString() == eventType
        );
        JsonObject payload = [];

        if (!definition.TryGetProperty("dataFields", out JsonElement fields))
        {
            return payload;
        }

        foreach (JsonElement field in fields.EnumerateArray())
        {
            string name = field.Text("valueName");
            string type = field.Text("valueType");

            // Dotted names describe a nested object.
            JsonObject target = payload;
            string[] path = name.Split('.');
            foreach (string segment in path[..^1])
            {
                target =
                    target[segment] as JsonObject
                    ?? (JsonObject)(target[segment] = new JsonObject());
            }

            string leaf = path[^1];
            target[leaf] = type switch
            {
                "Number" => 1,
                "Boolean" => true,
                "Object" => _objectSamples.TryGetValue(leaf, out string? shape)
                    ? JsonNode.Parse(shape)
                    : new JsonObject(),
                _ when type.StartsWith("Array", StringComparison.Ordinal) => new JsonArray(),
                _ => _enumSamples.TryGetValue(leaf, out string? sample) ? sample : "sample",
            };
        }

        return payload;
    }

    [SuppressMessage(
        "Design",
        "MA0045",
        Justification = "MSTest asks for the rows of a test synchronously."
    )]
    private static JsonElement[] ReadEvents()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "protocol.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return
        [
            .. document
                .RootElement.GetProperty("events")
                .EnumerateArray()
                .Select(e => e.Clone())
                .OrderBy(e => e.GetProperty("eventType").GetString(), StringComparer.Ordinal),
        ];
    }
}
