namespace ObsWebSocket.Codegen.Tasks;

/// <summary>Makes C# names from the names of the protocol.</summary>
internal static class Names
{
    /// <summary>Writes <c>sceneName</c> as <c>SceneName</c>.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name of a member.</returns>
    public static string Pascal(string name) => char.ToUpperInvariant(name[0]) + name[1..];

    /// <summary>Writes <c>SceneName</c> as <c>sceneName</c>.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name of a parameter.</returns>
    public static string Camel(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    /// <summary>Writes words such as <c>scene items</c> or <c>SRGB_OFF</c> as <c>SceneItems</c> and <c>SrgbOff</c>.</summary>
    /// <param name="words">The words.</param>
    /// <returns>The name of a type or member.</returns>
    public static string PascalWords(string words) =>
        string.Concat(
            words
                .Split([' ', '_'], StringSplitOptions.RemoveEmptyEntries)
                .Select(word => string.Create(word.Length, word, WriteWord))
        );

    private static void WriteWord(Span<char> name, string word)
    {
        _ = word.AsSpan().ToLowerInvariant(name);
        name[0] = char.ToUpperInvariant(name[0]);
    }
}
