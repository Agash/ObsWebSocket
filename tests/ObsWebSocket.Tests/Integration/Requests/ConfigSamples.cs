using System.Text.Json;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>The requests about the configuration. What is written is what was read.</summary>
internal static class ConfigSamples
{
    private const string Realm = "OBS_WEBSOCKET_DATA_REALM_PROFILE";
    private const string Slot = "obsws-test";

    public static IReadOnlyList<RequestSample> All { get; } =
    [
        new("GetPersistentData", (obs, token) =>
            obs.Client.Config.GetPersistentDataAsync(new(realm: Realm, slotName: Slot), token)
        ),
        new("SetPersistentData", (obs, token) =>
            obs.Client.Config.SetPersistentDataAsync(
                new(realm: Realm, slotName: Slot, slotValue: JsonElement.Parse("\"value\"")),
                token
            )
        ),
        new("GetSceneCollectionList", (obs, token) =>
            obs.Client.Config.GetSceneCollectionListAsync(token)
        ),
        new("SetCurrentSceneCollection", async (obs, token) =>
        {
            GetSceneCollectionListResponseData collections =
                await obs.Client.Config.GetSceneCollectionListAsync(token);
            await obs.Client.Config.SetCurrentSceneCollectionAsync(
                new(collections.CurrentSceneCollectionName),
                token
            );
        }),
        new("GetProfileList", (obs, token) => obs.Client.Config.GetProfileListAsync(token)),
        new("GetProfileParameter", (obs, token) =>
            obs.Client.Config.GetProfileParameterAsync(
                new(parameterCategory: "Output", parameterName: "Mode"),
                token
            )
        ),
        new("SetProfileParameter", async (obs, token) =>
        {
            GetProfileParameterResponseData mode = await obs.Client.Config.GetProfileParameterAsync(
                new(parameterCategory: "Output", parameterName: "Mode"),
                token
            );
            await obs.Client.Config.SetProfileParameterAsync(
                new(
                    parameterCategory: "Output",
                    parameterName: "Mode",
                    parameterValue: mode.ParameterValue ?? mode.DefaultParameterValue ?? "Simple"
                ),
                token
            );
        }),
        new("GetVideoSettings", (obs, token) => obs.Client.Config.GetVideoSettingsAsync(token)),
        new("SetVideoSettings", async (obs, token) =>
        {
            GetVideoSettingsResponseData video = await obs.Client.Config.GetVideoSettingsAsync(
                token
            );
            await obs.Client.Config.SetVideoSettingsAsync(
                new(
                    fpsNumerator: video.FpsNumerator,
                    fpsDenominator: video.FpsDenominator,
                    baseWidth: video.BaseWidth,
                    baseHeight: video.BaseHeight,
                    outputWidth: video.OutputWidth,
                    outputHeight: video.OutputHeight
                ),
                token
            );
        }),
        new("GetStreamServiceSettings", (obs, token) =>
            obs.Client.Config.GetStreamServiceSettingsAsync(token)
        ),
        new("SetStreamServiceSettings", async (obs, token) =>
        {
            GetStreamServiceSettingsResponseData service =
                await obs.Client.Config.GetStreamServiceSettingsAsync(token);
            // A fresh OBS has no settings, and refuses to be given none.
            JsonElement settings =
                service.StreamServiceSettings is { ValueKind: JsonValueKind.Object } existing
                && existing.GetPropertyCount() > 0
                    ? existing
                    : JsonElement.Parse("""{"server":"auto","service":"Twitch"}""");
            await obs.Client.Config.SetStreamServiceSettingsAsync(
                new(streamServiceType: service.StreamServiceType, streamServiceSettings: settings),
                token
            );
        }),
        new("GetRecordDirectory", (obs, token) => obs.Client.Config.GetRecordDirectoryAsync(token)),
        new("SetRecordDirectory", async (obs, token) =>
        {
            GetRecordDirectoryResponseData directory =
                await obs.Client.Config.GetRecordDirectoryAsync(token);
            await obs.Client.Config.SetRecordDirectoryAsync(new(directory.RecordDirectory), token);
        }),
    ];
}
