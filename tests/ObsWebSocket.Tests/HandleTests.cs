using ObsWebSocket.Core;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol.Events;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests;

/// <summary>
/// A handle encodes the choice OBS makes for you: a uuid wins outright, a name is read only when
/// no uuid was sent, the canvas is consulted only on the name path, and neither is
/// <c>MissingRequestField</c>. The type has to make the last one impossible and the middle two
/// automatic.
/// </summary>
[TestClass]
public sealed class HandleTests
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
    public void Handle_StringOrGuid_BecomesNameOrUuid()
    {
        SceneHandle byName = "Intro";
        SceneHandle byUuid = _uuid;

        Assert.AreEqual("Intro", byName.Name);
        Assert.IsNull(byName.Uuid);
        Assert.IsFalse(byName.IsResolved);

        Assert.IsNull(byUuid.Name);
        Assert.AreEqual("5d5db648-93a5-4985-bff8-45f4c9fe15f7", byUuid.Uuid);
        Assert.IsTrue(byUuid.IsResolved);
    }

    /// <summary>
    /// OBS writes uuids lowercase and hyphenated, on Windows through UuidCreate and elsewhere
    /// through uuid_unparse_lower, which is what Guid's "D" format produces.
    /// </summary>
    [TestMethod]
    public void Handle_FromGuid_FormatsLikeObs()
    {
        Assert.AreEqual("5d5db648-93a5-4985-bff8-45f4c9fe15f7", SceneHandle.FromUuid(_uuid).Uuid);
        Assert.AreEqual(
            SceneHandle.FromUuid("5d5db648-93a5-4985-bff8-45f4c9fe15f7"),
            SceneHandle.FromUuid(_uuid)
        );
    }

    /// <summary>
    /// A uuid read off the wire is never parsed, so a value OBS sends that is not a Guid cannot
    /// break a response.
    /// </summary>
    [TestMethod]
    public void Handle_FromUuidString_KeepsItVerbatim()
    {
        Assert.AreEqual("not-a-guid", SceneHandle.FromUuid("not-a-guid").Uuid);
    }

    /// <summary>
    /// OBS reads canvasUuid only on the name path, so carrying it on a resolved handle would be
    /// carrying a field the server ignores.
    /// </summary>
    [TestMethod]
    public void Handle_WithCanvas_ScopesNameButNotUuid()
    {
        var vertical = CanvasHandle.FromUuid(_uuid);

        Assert.AreEqual(vertical, SceneHandle.FromName("Intro", vertical).Canvas);
        Assert.AreEqual(CanvasHandle.Main, SceneHandle.FromUuid(_uuid).Canvas);
        Assert.AreEqual(vertical, vertical.Scene("Intro").Canvas);
    }

    [TestMethod]
    public void CanvasHandle_Main_HasNoUuid()
    {
        Assert.IsNull(CanvasHandle.Main.Uuid);
        Assert.IsFalse(CanvasHandle.Main.IsResolved);
        Assert.IsNull(CanvasHandle.Main.Name);
    }

    /// <summary>
    /// A scene is a source in OBS, and the requests that take a bare source accept either.
    /// </summary>
    [TestMethod]
    public void SourceHandle_FromSceneOrInput_Narrows()
    {
        Assert.AreEqual("Intro", SceneHandle.FromName("Intro").AsSource().Name);
        Assert.AreEqual(
            "5d5db648-93a5-4985-bff8-45f4c9fe15f7",
            SceneHandle.FromUuid(_uuid).AsSource().Uuid
        );
        Assert.AreEqual("Mic", InputHandle.FromName("Mic").AsSource().Name);
        Assert.AreEqual(
            "5d5db648-93a5-4985-bff8-45f4c9fe15f7",
            InputHandle.FromUuid(_uuid).AsSource().Uuid
        );
    }

    /// <summary>
    /// A scene item known only by its source name cannot be passed where an id is required, so
    /// the missing lookup is a compile error rather than a runtime one.
    /// </summary>
    [TestMethod]
    public void SceneHandle_Item_IdIsHandleNameIsUnresolved()
    {
        SceneHandle intro = "Intro";

        SceneItemHandle byId = intro.Item(3);
        Assert.AreEqual(3, byId.SceneItemId);
        Assert.AreEqual(intro, byId.Scene);

        UnresolvedSceneItem byName = intro.Item("Logo");
        Assert.AreEqual("Logo", byName.SourceName);
        Assert.AreEqual(intro, byName.Scene);
    }

    /// <summary>Filters have no uuid in the protocol, so the name is the identity.</summary>
    [TestMethod]
    public void FilterHandle_Created_NamedOnSource()
    {
        FilterHandle eq = InputHandle.FromName("Mic").Filter("EQ");

        Assert.AreEqual("EQ", eq.FilterName);
        Assert.AreEqual("Mic", eq.Source.Name);
    }

    [TestMethod]
    public void Handle_EmptyName_Throws()
    {
        _ = Assert.ThrowsExactly<ArgumentException>(() => SceneHandle.FromName(string.Empty));
        _ = Assert.ThrowsExactly<ArgumentException>(() => InputHandle.FromName(string.Empty));
        _ = Assert.ThrowsExactly<ArgumentException>(() => CanvasHandle.FromName(string.Empty));
        _ = Assert.ThrowsExactly<ArgumentException>(() =>
            InputHandle.FromName("Mic").Filter(string.Empty)
        );
    }

    [TestMethod]
    public void SceneItemHandle_NegativeId_Throws()
    {
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            SceneHandle.FromName("Intro").Item(-1)
        );
    }

    /// <summary>
    /// Handles are compared by what they address, so one built from a response equals one written
    /// by hand.
    /// </summary>
    [TestMethod]
    public void Handle_SameTarget_AreEqual()
    {
        Assert.AreEqual(SceneHandle.FromName("Intro"), (SceneHandle)"Intro");
        Assert.AreEqual(SceneHandle.FromUuid(_uuid), (SceneHandle)_uuid);
        Assert.AreNotEqual(SceneHandle.FromName("Intro"), SceneHandle.FromName("Outro"));

        // A name and a uuid are different addresses even when they point at one scene, because
        // nothing here has asked OBS which scene that is.
        Assert.AreNotEqual(SceneHandle.FromName("Intro"), SceneHandle.FromUuid(_uuid));
    }

    [TestMethod]
    public void Handle_ToString_DescribesTarget()
    {
        Assert.AreEqual("scene 'Intro'", SceneHandle.FromName("Intro").ToString());
        Assert.AreEqual("the main canvas", CanvasHandle.Main.ToString());
        Assert.AreEqual(
            "filter 'EQ' on source 'Mic'",
            InputHandle.FromName("Mic").Filter("EQ").ToString()
        );
        Assert.AreEqual(
            "item 3 in scene 'Intro'",
            SceneHandle.FromName("Intro").Item(3).ToString()
        );
    }

    /// <summary>
    /// An event already says which scene, by uuid. Reading the name back off it and addressing by
    /// name again is the round trip and the race the uuid was there to avoid.
    /// </summary>
    [TestMethod]
    public void EventPayload_WithUuid_ExposesResolvedHandle()
    {
        CurrentProgramSceneChangedPayload changed = new(
            sceneName: "Intro",
            sceneUuid: "5d5db648-93a5-4985-bff8-45f4c9fe15f7"
        );

        Assert.IsTrue(changed.Scene.IsResolved);
        Assert.AreEqual("5d5db648-93a5-4985-bff8-45f4c9fe15f7", changed.Scene.Uuid);
        Assert.IsNull(changed.Scene.Name);
    }

    /// <summary>
    /// A scene item needs both halves, and an event that reports one carries both.
    /// </summary>
    [TestMethod]
    public void EventPayload_WithSceneItem_ExposesResolvedItem()
    {
        SceneItemEnableStateChangedPayload changed = new(
            sceneName: "Intro",
            sceneUuid: "5d5db648-93a5-4985-bff8-45f4c9fe15f7",
            sceneItemId: 7,
            sceneItemEnabled: true
        );

        Assert.AreEqual(7, changed.SceneItem.SceneItemId);
        Assert.IsTrue(changed.SceneItem.Scene.IsResolved);
    }

    /// <summary>
    /// Creating something answers with its uuid, so the handle for it costs no second request.
    /// </summary>
    [TestMethod]
    public void CreateResponse_WithUuid_ExposesHandle()
    {
        CreateSceneResponseData created = new(sceneUuid: "5d5db648-93a5-4985-bff8-45f4c9fe15f7");

        Assert.IsTrue(created.Scene.IsResolved);
        Assert.AreEqual("5d5db648-93a5-4985-bff8-45f4c9fe15f7", created.Scene.Uuid);
    }

    /// <summary>
    /// The preview scene is null outside studio mode, and the protocol says so in prose rather
    /// than by marking the field optional. The accessor has to be nullable to match.
    /// </summary>
    [TestMethod]
    public void Payload_NullableUuidMissing_ReturnsNullHandle()
    {
        GetSceneListResponseData outsideStudioMode = new(
            scenes: [],
            currentProgramSceneName: "Intro",
            currentProgramSceneUuid: "5d5db648-93a5-4985-bff8-45f4c9fe15f7",
            currentPreviewSceneName: null,
            currentPreviewSceneUuid: null
        );

        Assert.IsNotNull(outsideStudioMode.CurrentProgramScene);
        Assert.IsNull(outsideStudioMode.CurrentPreviewScene);
    }
}
