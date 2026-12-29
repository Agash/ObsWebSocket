using System.Globalization;
using ObsWebSocket.Core;

namespace ObsWebSocket.Benchmarks;

/// <summary>Measures and writes a Markdown table with a row for each operation and format.</summary>
/// <param name="output">Takes the table.</param>
internal sealed class Report(TextWriter output)
{
    private const int Warmup = 60_000;
    private const int Rounds = 9;
    private const int PerRound = 40_000;

    /// <summary>Writes the head of the table.</summary>
    /// <returns>A task that ends when it is written.</returns>
    public async Task WriteHeaderAsync()
    {
        await output.WriteLineAsync("| Operation | Format | Size | Time | Allocated |");
        await output.WriteLineAsync("|---|---|--:|--:|--:|");
    }

    /// <summary>Measures an operation in both formats.</summary>
    /// <param name="name">What it does.</param>
    /// <param name="size">Gets the length of the message.</param>
    /// <param name="run">Does it once.</param>
    /// <returns>A task that ends when the rows are written.</returns>
    public async Task MeasureAsync(
        string name,
        Func<SerializationFormat, int> size,
        Func<SerializationFormat, object> run
    )
    {
        foreach (SerializationFormat format in Enum.GetValues<SerializationFormat>())
        {
            (double nanoseconds, long bytes) = Measure(() => run(format));
            await output.WriteLineAsync(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"| {name} | {format} | {size(format)} B | {nanoseconds:N0} ns | {bytes:N0} B |"
                )
            );
        }
    }

    // The fastest round is the one that other work on the computer disturbed least.
    private static (double Nanoseconds, long Bytes) Measure(Func<object> run)
    {
        for (int i = 0; i < Warmup; i++)
        {
            _ = run();
        }

        TimeSpan best = TimeSpan.MaxValue;
        long allocated = 0;
        for (int round = 0; round < Rounds; round++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = TimeProvider.System.GetTimestamp();
            for (int i = 0; i < PerRound; i++)
            {
                _ = run();
            }

            TimeSpan elapsed = TimeProvider.System.GetElapsedTime(start);
            best = elapsed < best ? elapsed : best;
            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        }

        return (best.TotalNanoseconds / PerRound, allocated / PerRound);
    }
}
