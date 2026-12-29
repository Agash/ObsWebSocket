using System.Text.Json;

namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>The requests about filters.</summary>
internal static class FilterSamples
{
    public static IReadOnlyList<RequestSample> All { get; } =
    [
        new("GetSourceFilterKindList", (obs, token) =>
            obs.Client.Filters.GetSourceFilterKindListAsync(token)
        ),
        new("GetSourceFilterList", (obs, token) =>
            obs.Client.Filters.GetSourceFilterListAsync(new(sourceName: obs.Color), token)
        ),
        new("GetSourceFilterDefaultSettings", (obs, token) =>
            obs.Client.Filters.GetSourceFilterDefaultSettingsAsync(
                new(obs.Kinds.ColorFilter),
                token
            )
        ),
        new("GetSourceFilter", (obs, token) =>
            obs.Client.Filters.GetSourceFilterAsync(new(obs.Filter, sourceName: obs.Color), token)
        ),
        new("CreateSourceFilter", CreateAndRemoveAsync),
        new("RemoveSourceFilter", CreateAndRemoveAsync),
        new("SetSourceFilterName", async (obs, token) =>
        {
            string renamed = $"{obs.Filter}-renamed";
            await obs.Client.Filters.SetSourceFilterNameAsync(
                new(filterName: obs.Filter, newFilterName: renamed, sourceName: obs.Color),
                token
            );
            await obs.Client.Filters.SetSourceFilterNameAsync(
                new(filterName: renamed, newFilterName: obs.Filter, sourceName: obs.Color),
                token
            );
        }),
        new("SetSourceFilterIndex", (obs, token) =>
            obs.Client.Filters.SetSourceFilterIndexAsync(
                new(obs.Filter, filterIndex: 0, sourceName: obs.Color),
                token
            )
        ),
        new("SetSourceFilterEnabled", (obs, token) =>
            obs.Client.Filters.SetSourceFilterEnabledAsync(
                new(obs.Filter, filterEnabled: true, sourceName: obs.Color),
                token
            )
        ),
        new("SetSourceFilterSettings", (obs, token) =>
            obs.Client.Filters.SetSourceFilterSettingsAsync(
                new(
                    filterName: obs.Filter,
                    filterSettings: JsonElement.Parse("""{"opacity":0.5}"""),
                    sourceName: obs.Color
                ),
                token
            )
        ),
    ];

    private static async Task CreateAndRemoveAsync(LiveScene obs, CancellationToken token)
    {
        const string Name = "obsws-test-extra";
        await obs.Client.Filters.CreateSourceFilterAsync(
            new(filterName: Name, filterKind: obs.Kinds.ColorFilter, sourceName: obs.Color),
            token
        );
        await obs.Client.Filters.RemoveSourceFilterAsync(new(Name, sourceName: obs.Color), token);
    }
}
