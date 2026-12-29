using System.Text.Json;
using ObsWebSocket.Tests.Integration.Requests;

namespace ObsWebSocket.Tests;

/// <summary>Checks that the live tests know every request of the protocol.</summary>
[TestClass]
public sealed class RequestSamplesTests
{
    [TestMethod]
    public void Requests_OfTheProtocol_AreSentOrHaveAReason()
    {
        using var protocol = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "protocol.json"))
        );
        string[] requests =
        [
            .. protocol
                .RootElement.GetProperty("requests")
                .EnumerateArray()
                .Select(request => request.GetProperty("requestType").GetString() ?? string.Empty),
        ];

        Assert.AreSequenceEqual(
            requests.Order(StringComparer.Ordinal),
            RequestSamples
                .All.Keys.Concat(RequestSamples.SentElsewhere.Keys)
                .Concat(RequestSamples.NotSent.Keys)
                .Order(StringComparer.Ordinal)
        );
    }
}
