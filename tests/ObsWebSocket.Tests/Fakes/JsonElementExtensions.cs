using System.Text.Json;

namespace ObsWebSocket.Tests.Fakes;

internal static class JsonElementExtensions
{
    /// <summary>Reads a text that has to be there.</summary>
    /// <param name="element">The object with the text.</param>
    /// <param name="property">The property that holds it.</param>
    /// <returns>The text.</returns>
    public static string Text(this JsonElement element, string property) =>
        element.GetProperty(property).Text();

    /// <summary>Reads a value that has to be a text.</summary>
    /// <param name="element">The value.</param>
    /// <returns>The text.</returns>
    public static string Text(this JsonElement element) =>
        element.GetString() ?? throw new JsonException("The text is null.");
}
