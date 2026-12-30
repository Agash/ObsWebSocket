using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>
/// The smaller public surface around the client: option validation, the event and batch
/// conveniences, reading batch results, and the exception types callers catch.
/// </summary>
[TestClass]
public sealed class ClientSurfaceTests
{
    private const int TestTimeout = 30_000;

    public TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow(null, "ServerUri is required")]
    [DataRow("http", "scheme must be ws or wss")]
    public void Validate_EndpointNotWebSocket_Fails(string? scheme, string expected)
    {
        ObsWebSocketClientOptions options = new()
        {
            ServerUri = scheme is null ? null : new Uri(scheme + "://localhost:4455"),
        };

        ValidateOptionsResult result = new ObsWebSocketClientOptionsValidator().Validate(
            name: null,
            options
        );

        Assert.IsTrue(result.Failed);
        Assert.Contains(expected, result.FailureMessage);
    }

    [TestMethod]
    [DataRow(nameof(ObsWebSocketClientOptions.HandshakeTimeout), 0)]
    [DataRow(nameof(ObsWebSocketClientOptions.RequestTimeout), 0)]
    [DataRow(nameof(ObsWebSocketClientOptions.InitialReconnectDelay), -1)]
    [DataRow(nameof(ObsWebSocketClientOptions.MaxReconnectDelay), -1)]
    [DataRow(nameof(ObsWebSocketClientOptions.MaxIncomingMessageBytes), 0)]
    public void Validate_NumberOutOfRange_Fails(string expected, int value)
    {
        ObsWebSocketClientOptions options = new() { ServerUri = new Uri("ws://localhost:4455") };
        switch (expected)
        {
            case nameof(options.HandshakeTimeout):
                options.HandshakeTimeout = TimeSpan.FromSeconds(value);
                break;
            case nameof(options.RequestTimeout):
                options.RequestTimeout = TimeSpan.FromSeconds(value);
                break;
            case nameof(options.InitialReconnectDelay):
                options.InitialReconnectDelay = TimeSpan.FromSeconds(value);
                break;
            case nameof(options.MaxReconnectDelay):
                options.MaxReconnectDelay = TimeSpan.FromSeconds(value);
                break;
            default:
                options.MaxIncomingMessageBytes = value;
                break;
        }

        ValidateOptionsResult result = new ObsWebSocketClientOptionsValidator().Validate(
            name: null,
            options
        );

        Assert.IsTrue(result.Failed);
        Assert.Contains(expected, result.FailureMessage);
    }

    [TestMethod]
    public void Validate_ShrinkingBackoff_Fails()
    {
        ObsWebSocketClientOptions options = new()
        {
            ServerUri = new Uri("wss://localhost:4455"),
            ReconnectBackoffMultiplier = 0.5,
        };

        ValidateOptionsResult result = new ObsWebSocketClientOptionsValidator().Validate(
            name: null,
            options
        );

        Assert.IsTrue(result.Failed);
        Assert.Contains("ReconnectBackoffMultiplier", result.FailureMessage);
    }

    [TestMethod]
    public void Validate_DefaultsWithEndpoint_Succeeds()
    {
        ValidateOptionsResult result = new ObsWebSocketClientOptionsValidator().Validate(
            name: null,
            new ObsWebSocketClientOptions { ServerUri = new Uri("ws://localhost:4455") }
        );

        Assert.IsTrue(result.Succeeded);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task WaitForEventAsync_EachOverload_ReturnsArrivingEvent()
    {
        FakeObsServer server = new();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );
        ObsWebSocketClient client = fake.Client;
        const string Payload = """{"sceneName":"Live","sceneUuid":"p"}""";

        Task<CurrentProgramSceneChangedEventArgs> untimed =
            client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
                TestContext.CancellationToken
            );
        Task<CurrentProgramSceneChangedEventArgs> timed =
            client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
                TimeSpan.FromSeconds(10),
                TestContext.CancellationToken
            );
        Task<CurrentProgramSceneChangedEventArgs> filtered =
            client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
                e => e.EventData.SceneName == "Live",
                TestContext.CancellationToken
            );

        server.RaiseEvent("CurrentProgramSceneChanged", Payload);

        foreach (
            Task<CurrentProgramSceneChangedEventArgs> wait in new[] { untimed, timed, filtered }
        )
        {
            Assert.AreEqual(
                "Live",
                (
                    await wait.WaitAsync(
                        TimeSpan.FromSeconds(10),
                        TimeProvider.System,
                        TestContext.CancellationToken
                    )
                )
                    .EventData
                    .SceneName
            );
        }
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task WaitForEventAsync_UntimedAndCancelled_ThrowsOperationCanceled()
    {
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            new FakeObsServer(),
            cancellationToken: TestContext.CancellationToken
        );
        using CancellationTokenSource cancel = new();

        Task<CurrentProgramSceneChangedEventArgs> wait =
            fake.Client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(cancel.Token);
        await cancel.CancelAsync();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => wait);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task CallBatchAsync_BuiltInline_ResultsAddressableByReference()
    {
        FakeObsServer server = new();
        _ = server.Returns("GetStudioModeEnabled", """{"studioModeEnabled":true}""");
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        BatchRef<GetStudioModeEnabledResponseData>? studio = null;
        BatchResults results = await fake.Client.CallBatchAsync(
            batch => studio = batch.Ui.GetStudioModeEnabled(),
            cancellationToken: TestContext.CancellationToken
        );

        Assert.IsNotNull(studio);
        Assert.IsTrue(results.Get(studio.Value).StudioModeEnabled);
        Assert.IsTrue(results.TryGet(studio.Value, out GetStudioModeEnabledResponseData? read));
        Assert.IsTrue(read.StudioModeEnabled);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task CallBatchAsync_Parallel_RefusesTypedReads()
    {
        FakeObsServer server = new();
        _ = server.Returns("GetStudioModeEnabled", """{"studioModeEnabled":true}""");
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        ObsBatchBuilder builder = [];
        BatchRef<GetStudioModeEnabledResponseData> studio = builder.Ui.GetStudioModeEnabled();

        BatchResults results = await fake.Client.CallBatchAsync(
            builder,
            executionType: RequestBatchExecutionType.Parallel,
            cancellationToken: TestContext.CancellationToken
        );

        // OBS mis-pairs payloads under parallel execution, so reading one is refused.
#pragma warning disable OBSWS002 // The refusal is what the test is about.
        _ = Assert.ThrowsExactly<ObsWebSocketException>(() => results.Get(studio));
        Assert.IsFalse(results.TryGet(studio, out GetStudioModeEnabledResponseData? _));
#pragma warning restore OBSWS002
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task CallBatchAsync_NullBatch_Throws()
    {
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            new FakeObsServer(),
            cancellationToken: TestContext.CancellationToken
        );

        // ! The missing argument is what the test is about.
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() =>
            fake.Client.CallBatchAsync(
                (ObsBatchBuilder)null!,
                cancellationToken: TestContext.CancellationToken
            )
        );
        // ! The missing argument is what the test is about.
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() =>
            fake.Client.CallBatchAsync(
                (Action<ObsBatchBuilder>)null!,
                cancellationToken: TestContext.CancellationToken
            )
        );
    }

    [TestMethod]
    public void PublicExceptions_StandardConstructors_CarryMessageAndCause()
    {
        InvalidOperationException cause = new("cause");

        foreach (Type type in PublicExceptions())
        {
            ConstructorInfo? withMessage = type.GetConstructor([typeof(string)]);
            ConstructorInfo? withCause = type.GetConstructor([typeof(string), typeof(Exception)]);
            ConstructorInfo? empty = type.GetConstructor(Type.EmptyTypes);

            Assert.IsNotNull(withMessage, $"{type.Name} lacks a message constructor");
            Assert.IsNotNull(withCause, $"{type.Name} lacks a message and cause constructor");
            Assert.IsNotNull(empty, $"{type.Name} lacks a parameterless constructor");

            var fromMessage = (Exception)withMessage.Invoke(["broke"]);
            Assert.AreEqual("broke", fromMessage.Message, type.Name);

            var fromCause = (Exception)withCause.Invoke(["broke", cause]);
            Assert.AreSame(cause, fromCause.InnerException, type.Name);

            _ = (Exception)empty.Invoke([]);
        }
    }

    [SuppressMessage(
        "ApiDesign",
        "RS0030",
        Justification = "Every exception is tested, a new one without adding it to a list. The tests are never trimmed."
    )]
    private static IEnumerable<Type> PublicExceptions() =>
        typeof(ObsWebSocketException)
            .Assembly.GetExportedTypes()
            .Where(t => typeof(Exception).IsAssignableFrom(t) && !t.IsAbstract);
}
