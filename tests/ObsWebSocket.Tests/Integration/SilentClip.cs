using System.Buffers.Binary;

namespace ObsWebSocket.Tests.Integration;

/// <summary>Writes a clip for the media source to play.</summary>
internal static class SilentClip
{
    private const int HeaderLength = 44;
    private const int SamplesPerSecond = 8000;

    private static readonly TimeSpan _duration = TimeSpan.FromSeconds(30);

    private static readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Gets the clip, a WAV file with silence. It stays beside the tests, since OBS keeps it open for a while after its
    /// source was removed.
    /// </summary>
    /// <param name="cancellationToken">Stops it.</param>
    /// <returns>The path of the file.</returns>
    public static async Task<string> GetPathAsync(CancellationToken cancellationToken)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "silence.wav");
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(path))
            {
                await File.WriteAllBytesAsync(path, Create(), cancellationToken);
            }

            return path;
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    // 8 bits and one channel.
    private static byte[] Create()
    {
        int samples = (int)(_duration.TotalSeconds * SamplesPerSecond);
        byte[] file = new byte[HeaderLength + samples];
        Span<byte> header = file.AsSpan(0, HeaderLength);
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], file.Length - 8);
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], SamplesPerSecond);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], SamplesPerSecond);
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], 8);
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[40..], samples);
        file.AsSpan(HeaderLength).Fill(128);
        return file;
    }
}
