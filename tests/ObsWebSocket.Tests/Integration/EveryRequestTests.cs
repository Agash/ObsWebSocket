using ObsWebSocket.Core;
using ObsWebSocket.Tests.Integration.Requests;

namespace ObsWebSocket.Tests.Integration;

/// <summary>Sends every request of the protocol to OBS and reads every answer.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class EveryRequestTests(TestContext testContext)
{
    private static readonly Dictionary<SerializationFormat, LiveScene> _scenes = [];

    public static IEnumerable<(SerializationFormat Format, string RequestType)> Requests =>
        from format in Enum.GetValues<SerializationFormat>()
        from request in RequestSamples.All.Keys.Order(StringComparer.Ordinal)
        select (format, request);

    [ClassCleanup]
    public static async Task CleanUpAsync()
    {
        // The later one puts back what was in the program before it, which is the scene of the earlier one.
        foreach (LiveScene scene in _scenes.Values.Reverse())
        {
            await scene.DisposeAsync();
        }

        _scenes.Clear();
    }

    [TestMethod]
    [DynamicData(nameof(Requests))]
    public async Task Request_SentToObs_IsUnderstoodBothWays(
        SerializationFormat format,
        string requestType
    )
    {
        if (!_scenes.TryGetValue(format, out LiveScene? scene))
        {
            scene = await LiveScene.CreateAsync(format, testContext);
            _scenes.Add(format, scene);
        }

        RequestSample sample = RequestSamples.All[requestType];
        try
        {
            await sample.Send(scene, testContext.CancellationToken);
        }
        catch (ObsWebSocketRequestException refusal)
            when (refusal.RequestType == requestType
                && refusal.StatusCode is { } status
                && sample.Refusals.Contains(status)
            )
        {
            testContext.WriteLine($"Refused as expected: {refusal.Message}");
        }

        scene.AssertNothingLogged();
    }
}
