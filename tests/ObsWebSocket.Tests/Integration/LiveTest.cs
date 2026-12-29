using ObsWebSocket.Core;

namespace ObsWebSocket.Tests.Integration;

/// <summary>The base of the tests that talk to a running OBS.</summary>
/// <remarks>
/// A test fails when the client logged a warning, whatever else it checked: an event the client cannot read is only
/// logged, so that it does not end the connection, and would go unnoticed here.
/// </remarks>
/// <param name="testContext">The running test.</param>
public abstract class LiveTest(TestContext testContext)
{
    private LiveScene? _scene;

    /// <summary>Gets how long a test waits for something OBS should do at once.</summary>
    protected static TimeSpan Soon { get; } = TimeSpan.FromSeconds(10);

    /// <summary>Gets the running test.</summary>
    protected TestContext TestContext { get; } = testContext;

    /// <summary>Gets the token that ends with the test.</summary>
    protected CancellationToken Token => TestContext.CancellationToken;

    /// <summary>Removes what the test made in OBS, and checks what the client logged.</summary>
    /// <returns>A task that ends when it is done.</returns>
    [TestCleanup]
    public async Task CleanUpAsync()
    {
        if (_scene is null)
        {
            return;
        }

        await _scene.DisposeAsync();
        _scene.AssertNothingLogged();
    }

    /// <summary>Connects and makes a scene for the test.</summary>
    /// <param name="format">The format to talk in.</param>
    /// <returns>The scene.</returns>
    private protected async Task<LiveScene> ArrangeAsync(SerializationFormat format) =>
        _scene = await LiveScene.CreateAsync(format, TestContext);
}
