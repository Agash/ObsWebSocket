using System.Text.Json;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>
/// The generated operations exist to send the right identity field and no other. OBS resolves a
/// uuid before a name and reads the canvas only on the name path, so a handle that sent both would
/// be sending a field the server ignores, and one that sent neither would be
/// <c>MissingRequestField</c>.
/// </summary>
[TestClass]
public sealed class HandleOperationTests
{
    private static readonly Guid _uuid = new(
        0x5d5db648,
        0x93a5,
        0x4985,
        0xbf,
        0xf8,
        0x45,
        0xf4,
        0xc9,
        0xfe,
        0x15,
        0xf7
    ) /* 5d5db648-93a5-4985-bff8-45f4c9fe15f7 */
    ;

    [TestMethod]
    public async Task Operation_NameHandle_SendsNameOnly()
    {
        JsonElement sent = await CaptureAsync(
            (client, ct) => client.Scene("Intro").SetCurrentProgramAsync(ct)
        );

        Assert.AreEqual("Intro", sent.GetProperty("sceneName").GetString());
        Assert.IsFalse(
            sent.TryGetProperty("sceneUuid", out JsonElement uuid)
                && uuid.ValueKind is not JsonValueKind.Null,
            "a name handle must not also send a uuid"
        );
    }

    [TestMethod]
    public async Task Operation_UuidHandle_SendsUuidOnly()
    {
        JsonElement sent = await CaptureAsync(
            (client, ct) => client.Scene(_uuid).SetCurrentProgramAsync(ct)
        );

        Assert.AreEqual(
            "5d5db648-93a5-4985-bff8-45f4c9fe15f7",
            sent.GetProperty("sceneUuid").GetString()
        );
        Assert.IsFalse(
            sent.TryGetProperty("sceneName", out JsonElement name)
                && name.ValueKind is not JsonValueKind.Null,
            "a uuid handle must not also send a name"
        );
    }

    /// <summary>
    /// The canvas travels with a name, because that is the only path OBS reads it on.
    /// </summary>
    [TestMethod]
    public async Task Operation_CanvasScopedName_SendsCanvas()
    {
        var vertical = CanvasHandle.FromUuid(_uuid);

        JsonElement sent = await CaptureAsync(
            (client, ct) => client.Scene(vertical.Scene("Intro")).GetItemListAsync(ct)
        );

        Assert.AreEqual("Intro", sent.GetProperty("sceneName").GetString());
        Assert.AreEqual(
            "5d5db648-93a5-4985-bff8-45f4c9fe15f7",
            sent.GetProperty("canvasUuid").GetString()
        );
    }

    /// <summary>
    /// A composite handle supplies both halves of the identity: the scene, and the id inside it.
    /// </summary>
    [TestMethod]
    public async Task Operation_SceneItem_SendsSceneAndId()
    {
        JsonElement sent = await CaptureAsync(
            (client, ct) =>
                client
                    .SceneItem(SceneHandle.FromName("Intro").Item(7))
                    .SetEnabledAsync(sceneItemEnabled: false, ct)
        );

        Assert.AreEqual("Intro", sent.GetProperty("sceneName").GetString());
        Assert.AreEqual(7, sent.GetProperty("sceneItemId").GetInt32());
        Assert.IsFalse(sent.GetProperty("sceneItemEnabled").GetBoolean());
    }

    [TestMethod]
    public async Task Operation_Filter_SendsSourceAndName()
    {
        JsonElement sent = await CaptureAsync(
            (client, ct) =>
                client
                    .Filter(InputHandle.FromName("Mic").Filter("EQ"))
                    .SetEnabledAsync(filterEnabled: true, ct)
        );

        Assert.AreEqual("Mic", sent.GetProperty("sourceName").GetString());
        Assert.AreEqual("EQ", sent.GetProperty("filterName").GetString());
        Assert.IsTrue(sent.GetProperty("filterEnabled").GetBoolean());
    }

    /// <summary>
    /// A second reference in one request stays a parameter, because only one thing can be the
    /// subject. DuplicateSceneItem is the only request in the protocol shaped this way.
    /// </summary>
    [TestMethod]
    public async Task Operation_SecondReference_IsParameter()
    {
        JsonElement sent = await CaptureAsync(
            (client, ct) =>
                client
                    .SceneItem(SceneHandle.FromName("Intro").Item(7))
                    .DuplicateAsync(destinationScene: "Outro", cancellationToken: ct)
        );

        Assert.AreEqual("Intro", sent.GetProperty("sceneName").GetString());
        Assert.AreEqual(7, sent.GetProperty("sceneItemId").GetInt32());
        Assert.AreEqual("Outro", sent.GetProperty("destinationSceneName").GetString());
    }

    /// <summary>A bare string is a name, which is the whole point of the implicit conversion.</summary>
    [TestMethod]
    public async Task Operation_String_ConvertsImplicitly()
    {
        JsonElement sent = await CaptureAsync(
            (client, ct) => client.Input("Mic").ToggleMuteAsync(ct)
        );

        Assert.AreEqual("Mic", sent.GetProperty("inputName").GetString());
    }

    /// <summary>
    /// Captures the <c>requestData</c> of the request the action sends. OBS refuses it, because the answer is not what
    /// these tests are about.
    /// </summary>
    private static async Task<JsonElement> CaptureAsync(
        Func<ObsWebSocketClient, CancellationToken, Task> act
    )
    {
        FakeObsServer server = new() { RefuseRequests = true };
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(server);
        _ = await Assert.ThrowsAsync<ObsWebSocketException>(() =>
            act(fake.Client, CancellationToken.None)
        );
        return server.Messages[^1].Data.GetProperty("requestData");
    }
}
