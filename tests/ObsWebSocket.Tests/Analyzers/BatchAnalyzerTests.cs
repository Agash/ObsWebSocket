using ObsWebSocket.Analyzers;

namespace ObsWebSocket.Tests.Analyzers;

[TestClass]
public sealed class BatchAnalyzerTests(TestContext testContext)
{
    private const string Batch =
        "ObsBatchBuilder batch = []; BatchRef<ObsWebSocket.Core.Protocol.Responses.GetVersionResponseData> version = batch.General.GetVersion(); ";

    [TestMethod]
    [DataRow(
        "BatchResults results = await client.CallBatchAsync(batch, RequestBatchExecutionType.Parallel); _ = results.Get(version);",
        "results.Get(version)"
    )]
    [DataRow(
        "_ = (await client.CallBatchAsync(batch, RequestBatchExecutionType.Parallel).ConfigureAwait(false)).TryGet(version, out _);",
        "(await client.CallBatchAsync(batch, RequestBatchExecutionType.Parallel).ConfigureAwait(false)).TryGet(version, out _)"
    )]
    public async Task Get_ParallelBatch_IsReported(string body, string place) =>
        Assert.AreSequenceEqual([$"OBSWS002 {place}"], await ReportsAsync(Batch + body));

    [TestMethod]
    [DataRow(
        "BatchResults results = await client.CallBatchAsync(batch); _ = results.Get(version);"
    )]
    [DataRow(
        "BatchResults results = await client.CallBatchAsync(batch, any); _ = results.Get(version);"
    )]
    [DataRow(
        "BatchResults results = await client.CallBatchAsync(batch, RequestBatchExecutionType.Parallel); results = await client.CallBatchAsync(batch); _ = results.Get(version);"
    )]
    [DataRow(
        "BatchResults results = await client.CallBatchAsync(batch, RequestBatchExecutionType.Parallel); _ = results.Count;"
    )]
    public async Task Get_NotKnownToBeParallel_IsFine(string body) =>
        Assert.IsEmpty(await ReportsAsync(Batch + body));

    [TestMethod]
    [DataRow("sleepMillis: 5", "RequestBatchExecutionType.Parallel")]
    [DataRow("sleepMillis: 5", "RequestBatchExecutionType.SerialFrame")]
    [DataRow("sleepFrames: 5", "RequestBatchExecutionType.SerialRealtime")]
    [DataRow("sleepFrames: 5", "null")]
    public async Task Sleep_DoesNotFitTheBatch_IsReported(string time, string type)
    {
        string sleep = $"batch.General.Sleep(new({time}))";
        Assert.AreSequenceEqual(
            [$"OBSWS003 {sleep}"],
            await ReportsAsync($"{Batch}{sleep}; await client.CallBatchAsync(batch, {type});")
        );
        Assert.AreSequenceEqual(
            [$"OBSWS003 {sleep}"],
            await ReportsAsync($"await client.CallBatchAsync(batch => {sleep}, {type});")
        );
    }

    [TestMethod]
    [DataRow("sleepMillis: 5", "null")]
    [DataRow("sleepMillis: 5", "RequestBatchExecutionType.SerialRealtime")]
    [DataRow("sleepFrames: 5", "RequestBatchExecutionType.SerialFrame")]
    [DataRow("sleepFrames: 5", "any")]
    public async Task Sleep_FitsTheBatch_IsFine(string time, string type) =>
        Assert.IsEmpty(
            await ReportsAsync(
                $"await client.CallBatchAsync(batch => batch.General.Sleep(new({time})), {type});"
            )
        );

    private Task<string[]> ReportsAsync(string body) =>
        AnalyzedCode.ReportsAsync(new BatchAnalyzer(), body, testContext.CancellationToken);
}
