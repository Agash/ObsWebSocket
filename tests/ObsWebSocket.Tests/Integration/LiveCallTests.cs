using System.Text.Json;
using System.Text.Json.Serialization;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration;

/// <summary>The ways to send a request to a running OBS.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed partial class LiveCallTests(TestContext testContext) : LiveTest(testContext)
{
    [TestMethod]
    [BothFormats]
    public async Task CallAsync_EveryKindOfData_GivesTheSameAnswer(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        GetSceneItemListResponseData expected = await obs.Client.SceneItems.GetSceneItemListAsync(
            new(sceneName: obs.Name),
            Token
        );
        var json = JsonElement.Parse($$"""{"sceneName":"{{obs.Name}}"}""");

        GetSceneItemListResponseData typed =
            await obs.Client.CallAsync<GetSceneItemListResponseData>(
                ObsRequest.Create("GetSceneItemList", json),
                cancellationToken: Token
            );
        ObsPayload own = await obs.Client.CallAsync(
            ObsRequest.Create(
                "GetSceneItemList",
                new OwnRequest(obs.Name),
                OwnContext.Default.OwnRequest
            ),
            cancellationToken: Token
        );

        Assert.HasCount(3, expected.SceneItems);
        Assert.HasCount(3, typed.SceneItems);
        JsonElement? answer = own.ToJson();
        Assert.IsNotNull(answer);
        Assert.AreEqual(3, answer.Value.GetProperty("sceneItems").GetArrayLength());
    }

    [TestMethod]
    [BothFormats]
    public async Task CallAsync_SeveralAtOnce_EachGetsItsAnswer(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        Task<GetVideoSettingsResponseData> video = obs.Client.Config.GetVideoSettingsAsync(Token);
        Task<GetInputSettingsResponseData> color = obs
            .Client.Input(obs.Color)
            .GetSettingsAsync(Token);
        Task<GetInputSettingsResponseData> audio = obs
            .Client.Input(obs.Audio)
            .GetSettingsAsync(Token);
        await Task.WhenAll(video, color, audio);

        Assert.IsNotNull((await video).FpsNumerator);
        Assert.AreEqual(obs.Kinds.Color, (await color).InputKind);
        Assert.AreEqual(obs.Kinds.AudioCapture, (await audio).InputKind);
    }

    [TestMethod]
    [BothFormats]
    public async Task CallAsync_Refused_ThrowsWithTheReason(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        ObsWebSocketRequestException exception =
            await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(() =>
                obs.Client.SceneItems.GetSceneItemListAsync(
                    new(sceneName: "obsws-test-absent"),
                    Token
                )
            );

        Assert.AreEqual("GetSceneItemList", exception.RequestType);
        Assert.AreEqual(RequestStatusCode.ResourceNotFound, exception.StatusCode);
    }

    internal sealed record OwnRequest([property: JsonPropertyName("sceneName")] string SceneName);

    [JsonSourceGenerationOptions(
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    )]
    [JsonSerializable(typeof(OwnRequest))]
    internal sealed partial class OwnContext : JsonSerializerContext;
}
