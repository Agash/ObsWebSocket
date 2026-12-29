namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>A kind of thing in OBS that a request can be about.</summary>
/// <param name="Name">Its name, such as <c>SceneItem</c>.</param>
/// <param name="Description">Its name in a sentence.</param>
/// <param name="Words">
/// What the names of its requests call it. <c>SetSceneItemEnabled</c> is <c>SetEnabled</c> on a scene item.
/// </param>
internal sealed record Entity(string Name, string Description, IReadOnlyList<string> Words)
{
    /// <summary>A scene.</summary>
    public static readonly Entity Scene = new("Scene", "scene", ["Scene"]);

    /// <summary>An input.</summary>
    public static readonly Entity Input = new("Input", "input", ["Input"]);

    /// <summary>A source: a scene or an input.</summary>
    public static readonly Entity Source = new("Source", "source", ["Source"]);

    /// <summary>A source as it is placed in a scene.</summary>
    public static readonly Entity SceneItem = new("SceneItem", "scene item", ["SceneItem"]);

    /// <summary>A filter of a source.</summary>
    public static readonly Entity Filter = new("Filter", "filter", ["SourceFilter", "Filter"]);

    /// <summary>A canvas.</summary>
    public static readonly Entity Canvas = new("Canvas", "canvas", ["Canvas"]);

    /// <summary>Gets the type that says which one.</summary>
    public string HandleType => $"{Name}Handle";

    /// <summary>Gets the type with the requests about one.</summary>
    public string OperationsType => $"{Name}Operations";

    /// <summary>Finds what a field such as <c>sceneName</c> or <c>destinationSceneUuid</c> names.</summary>
    /// <param name="role">The name of the field without <c>Name</c> or <c>Uuid</c>.</param>
    /// <returns>The kind, or <see langword="null"/> when no request can be about it.</returns>
    public static Entity? OfRole(string role) =>
        role switch
        {
            "scene" or "destinationScene" or "currentProgramScene" or "currentPreviewScene" =>
                Scene,
            "input" => Input,
            "source" => Source,
            "canvas" => Canvas,
            _ => null,
        };

    /// <summary>Shortens the names of the requests about it.</summary>
    /// <param name="requests">The names.</param>
    /// <returns>The short names by the full ones. Two that would become the same stay as they are.</returns>
    public IReadOnlyDictionary<string, string> ShortNames(IEnumerable<string> requests) =>
        requests
            .GroupBy(Shorten, StringComparer.Ordinal)
            .SelectMany(names =>
                names.Select(name => (name, Short: names.Count() is 1 ? names.Key : name))
            )
            .ToDictionary(pair => pair.name, pair => pair.Short, StringComparer.Ordinal);

    private string Shorten(string request)
    {
        string? word = Words.FirstOrDefault(word =>
            request.Contains(word, StringComparison.Ordinal)
        );
        return word is null
            ? request
            : request.Remove(request.IndexOf(word, StringComparison.Ordinal), word.Length);
    }
}
