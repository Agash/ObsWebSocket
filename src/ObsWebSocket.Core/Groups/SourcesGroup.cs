using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>Sources</c> category, alongside its generated requests.</summary>
public readonly partial struct SourcesGroup
{
    /// <summary>Tells whether there is an input, a scene or a group of that name.</summary>
    /// <param name="sourceName">The name.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Whether the name is taken by one of them.</returns>
    public async Task<bool> SourceExistsAsync(
        string sourceName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(sourceName);
        GetInputListResponseData inputs = await client
            .Inputs.GetInputListAsync(new GetInputListRequestData(), cancellationToken)
            .ConfigureAwait(false);
        if (inputs.Inputs.Any(input => input.InputName == sourceName))
        {
            return true;
        }

        if (
            await client
                .Scenes.SceneExistsAsync(sourceName, cancellationToken)
                .ConfigureAwait(false)
        )
        {
            return true;
        }

        GetGroupListResponseData groups = await client
            .Scenes.GetGroupListAsync(cancellationToken)
            .ConfigureAwait(false);
        return groups.Groups.Contains(sourceName, StringComparer.Ordinal);
    }

    /// <summary>Takes a screenshot of a source.</summary>
    /// <param name="source">The source, by name or uuid.</param>
    /// <param name="imageFormat">The format, one of those <c>GetVersion</c> lists.</param>
    /// <param name="width">The width to scale to, from 8 to 4096.</param>
    /// <param name="height">The height to scale to, from 8 to 4096.</param>
    /// <param name="compressionQuality">
    /// The quality, from 0 for the smallest file to 100 for the best picture, or <see langword="null"/> for the
    /// default of the format.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The image file.</returns>
    /// <exception cref="ObsWebSocketRequestException">
    /// OBS refuses, for example because there is no such source or because it has nothing to show.
    /// </exception>
    /// <exception cref="ObsWebSocketSerializationException">OBS sent no image.</exception>
    public async Task<byte[]> GetSourceScreenshotBytesAsync(
        SourceHandle source,
        string imageFormat = "png",
        int? width = null,
        int? height = null,
        int? compressionQuality = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(imageFormat);
        GetSourceScreenshotResponseData response = await client
            .Sources.GetSourceScreenshotAsync(
                new GetSourceScreenshotRequestData(
                    imageFormat: imageFormat,
                    canvasUuid: source.Canvas.Uuid,
                    sourceName: source.Name,
                    sourceUuid: source.Uuid,
                    imageWidth: width,
                    imageHeight: height,
                    imageCompressionQuality: compressionQuality
                ),
                cancellationToken
            )
            .ConfigureAwait(false);
        return DecodeImageData(response.ImageData);
    }

    /// <summary>Has OBS save a screenshot of a source to a file on its own computer.</summary>
    /// <param name="source">The source, by name or uuid.</param>
    /// <param name="filePath">The file, as the computer OBS runs on names it.</param>
    /// <param name="imageFormat">The format, one of those <c>GetVersion</c> lists.</param>
    /// <param name="width">The width to scale to, from 8 to 4096.</param>
    /// <param name="height">The height to scale to, from 8 to 4096.</param>
    /// <param name="compressionQuality">
    /// The quality, from 0 for the smallest file to 100 for the best picture, or <see langword="null"/> for the
    /// default of the format.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the file is written.</returns>
    /// <exception cref="ObsWebSocketRequestException">
    /// OBS refuses, for example because there is no such source or because it cannot write the file.
    /// </exception>
    public Task SaveSourceScreenshotToFileAsync(
        SourceHandle source,
        string filePath,
        string imageFormat = "png",
        int? width = null,
        int? height = null,
        int? compressionQuality = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        ArgumentException.ThrowIfNullOrEmpty(imageFormat);
        return client.Sources.SaveSourceScreenshotAsync(
            new SaveSourceScreenshotRequestData(
                imageFormat: imageFormat,
                imageFilePath: filePath,
                canvasUuid: source.Canvas.Uuid,
                sourceName: source.Name,
                sourceUuid: source.Uuid,
                imageWidth: width,
                imageHeight: height,
                imageCompressionQuality: compressionQuality
            ),
            cancellationToken
        );
    }

    /// <summary>
    /// Looks up a source's uuid. A source is a scene or an input, so this may take two lookups.
    /// </summary>
    /// <remarks>
    /// Inputs are checked first, because the requests that take a bare source are mostly about
    /// inputs, so the scene list is usually never fetched at all.
    /// </remarks>
    /// <param name="source">The source to resolve. Already-resolved handles are returned unchanged.</param>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <exception cref="ObsWebSocketResourceNotFoundException">
    /// Thrown when neither the inputs nor the scenes have that name.
    /// </exception>
    public async ValueTask<SourceHandle> ResolveAsync(
        SourceHandle source,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.IsResolved)
        {
            return source;
        }

        GetInputListResponseData inputs = await client
            .Inputs.GetInputListAsync(new GetInputListRequestData(), cancellationToken)
            .ConfigureAwait(false);

        ObsInput? input = inputs.Inputs.FirstOrDefault(i =>
            string.Equals(i.InputName, source.Name, StringComparison.Ordinal)
        );
        if (input is not null)
        {
            return SourceHandle.FromUuid(input.InputUuid);
        }

        GetSceneListResponseData scenes = await client
            .Scenes.GetSceneListAsync(
                new GetSceneListRequestData(canvasUuid: source.Canvas.Uuid),
                cancellationToken
            )
            .ConfigureAwait(false);

        ObsScene? scene = scenes.Scenes.FirstOrDefault(s =>
            string.Equals(s.SceneName, source.Name, StringComparison.Ordinal)
        );

        return scene is not null
            ? SourceHandle.FromUuid(scene.SceneUuid)
            : throw ObsWebSocketResourceNotFoundException.For(
                "source",
                source.RequiredName,
                [
                    .. inputs.Inputs.Select(i => i.InputName),
                    .. scenes.Scenes.Select(s => s.SceneName),
                ],
                source.Canvas
            );
    }

    /// <summary>Reads the image out of a data URI, or out of Base64 alone.</summary>
    /// <param name="imageData">What OBS sent.</param>
    /// <returns>The image file.</returns>
    /// <exception cref="ObsWebSocketSerializationException">There is no image in it.</exception>
    internal static byte[] DecodeImageData(string? imageData)
    {
        if (string.IsNullOrEmpty(imageData))
        {
            throw new ObsWebSocketSerializationException("OBS sent no image.");
        }

        int comma = imageData.IndexOf(',', StringComparison.Ordinal);
        try
        {
            return Convert.FromBase64String(imageData[(comma + 1)..]);
        }
        catch (FormatException exception)
        {
            throw new ObsWebSocketSerializationException(
                "The image OBS sent is not valid Base64.",
                exception
            );
        }
    }
}
