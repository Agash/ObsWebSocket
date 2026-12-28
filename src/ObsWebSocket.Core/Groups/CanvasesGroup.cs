using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Core;

public readonly partial struct CanvasesGroup
{
    /// <summary>
    /// Looks up a canvas's uuid.
    /// </summary>
    /// <remarks>
    /// The one lookup the protocol cannot express itself: no request takes a canvas name, so this
    /// is the only way to address a canvas you know by name. It is what obs-websocket-js was
    /// considering adding as a helper for the same reason.
    /// </remarks>
    /// <param name="canvas">The canvas to resolve. The main canvas and resolved handles come back unchanged.</param>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <exception cref="ObsWebSocketResourceNotFoundException">
    /// Thrown when no canvas has that name, listing the canvases that do exist.
    /// </exception>
    public async ValueTask<CanvasHandle> ResolveAsync(
        CanvasHandle canvas,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(canvas);
        if (canvas.IsResolved || canvas.Name is null)
        {
            return canvas;
        }

        GetCanvasListResponseData canvases = await this.GetCanvasListAsync(cancellationToken)
            .ConfigureAwait(false);

        ObsCanvas? match = canvases.Canvases.Find(c =>
            string.Equals(c.CanvasName, canvas.Name, StringComparison.Ordinal)
        );

        return match is not null
            ? CanvasHandle.FromUuid(match.CanvasUuid)
            : throw ObsWebSocketResourceNotFoundException.For(
                "canvas",
                canvas.Name,
                canvases.Canvases.ConvertAll(c => c.CanvasName),
                null
            );
    }
}
