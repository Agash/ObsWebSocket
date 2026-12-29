using ObsWebSocket.Analyzers;
using ObsWebSocket.Analyzers.CodeFixes;

namespace ObsWebSocket.Tests.Analyzers;

[TestClass]
public sealed class RequestArgumentsAnalyzerTests(TestContext testContext)
{
    [TestMethod]
    [DataRow("await client.Inputs.GetInputVolumeAsync(new(\"Mic\"));", "\"Mic\"")]
    [DataRow("_ = new SetSceneItemEnabledRequestData(7, true, sceneName: \"Live\");", "7")]
    [DataRow("_ = new SetSceneItemEnabledRequestData(7, true, \"canvas\");", "7")]
    public async Task Request_OrderDecidesTheField_IsReported(string body, string place) =>
        Assert.AreSequenceEqual(
            [$"OBSWS001 {place}"],
            await AnalyzedCode.ReportsAsync(
                new RequestArgumentsAnalyzer(),
                body,
                testContext.CancellationToken
            )
        );

    [TestMethod]
    [DataRow("await client.Scenes.CreateSceneAsync(new(\"Intro\"));")]
    [DataRow("await client.Inputs.GetInputVolumeAsync(new(inputName: \"Mic\"));")]
    [DataRow("await client.Inputs.GetInputVolumeAsync(new() { InputName = \"Mic\" });")]
    [DataRow("_ = new ObsRequest(\"GetVersion\");")]
    public async Task Request_FieldsAreClear_IsFine(string body) =>
        Assert.IsEmpty(
            await AnalyzedCode.ReportsAsync(
                new RequestArgumentsAnalyzer(),
                body,
                testContext.CancellationToken
            )
        );

    [TestMethod]
    public async Task Fix_ArgumentsWithoutNames_WritesTheNames() =>
        Assert.AreEqual(
            "_ = new SetSceneItemEnabledRequestData(sceneItemId: 7, sceneItemEnabled: true, sceneName: \"Live\");",
            await AnalyzedCode.FixAsync(
                new RequestArgumentsAnalyzer(),
                new NameArgumentsCodeFix(),
                "_ = new SetSceneItemEnabledRequestData(7, true, sceneName: \"Live\");",
                testContext.CancellationToken
            )
        );
}
