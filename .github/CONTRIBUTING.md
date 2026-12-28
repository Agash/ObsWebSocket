# Contributing to ObsWebSocket.Core

Bug reports, ideas and pull requests are welcome. Please look through the
[issues](https://github.com/Agash/ObsWebSocket/issues) first. For a bug, include the version of the package, of
OBS Studio and of .NET, your operating system, and the log of the client if you have it.

## Set up

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0).

```bash
git clone https://github.com/Agash/ObsWebSocket.git
cd ObsWebSocket
dotnet build
dotnet test --filter "TestCategory!=Integration"
```

### Tests against a running OBS

The integration tests call every request over both formats and need an OBS with its WebSocket server enabled.
**They change scenes, inputs and profiles, so use an OBS that is not set up for streaming.** Without a configured
OBS they report inconclusive.

```bash
dotnet test --project tests/ObsWebSocket.Tests --framework net11.0 -- \
  --test-parameter Obs.ServerUri=ws://localhost:4455 --test-parameter Obs.Password=secret
```

The environment variables `Obs__ServerUri` and `Obs__Password`, or a `testsettings.local.json` with an `Obs`
section, work too. `Obs__Required=true` makes a missing OBS a failure.

Start OBS anew for each run. The tests reset its video, and listing the outputs afterwards can crash OBS
([#25](https://github.com/Agash/ObsWebSocket/issues/25)).

## House rules

- **Warnings are errors.** `TreatWarningsAsErrors` is on. Fix the diagnostic rather than suppressing
  it; a `NoWarn` or `#pragma` needs a comment saying why the rule genuinely does not apply.
- **Nullable reference types are enabled** everywhere. No `!` without a reason.
- **All I/O is async**, with a `CancellationToken` accepted and propagated. No `.Result`,
  `.GetAwaiter().GetResult()`, or `Thread.Sleep`.
- **Public API carries XML documentation.**
- **The package is trim- and AOT-clean.** `IsAotCompatible` is set, so the trim and AOT analyzers run
  on every build. Serialization goes through a source-generated `JsonSerializerContext`, never the
  reflection-based `JsonSerializer` overloads.

## How the client is built

- `Wire/` reads and writes messages, with one `ObsWireFormat` for JSON and one for MessagePack. Message data
  stays as bytes in an `ObsPayload` until someone reads it.
- `Connection/ObsConnection` is one connection, from the handshake to the close. Everything that belongs to a
  connection lives there, and a reconnect creates a new one.
- `Connection/ConnectionLoop` connects, waits between attempts and reconnects.
- `Requests/RequestSender` sends requests and batches, with timeouts, retries and metrics.
- `ObsWebSocketClient` is the public surface over these.

Options a connection is built from go in `ObsConnectionSettings`; changing one of them means a new connection.
The others are read for each call.

## The protocol definition

The request and event types are generated from `protocol.json`, which is checked in and pinned by
upstream commit and SHA-256 in `protocol.lock.json`. The build verifies that hash and never fetches
anything, so the same revision of this repository always generates the same public API.

Editing `protocol.json` by hand therefore fails the build. To move to a newer upstream revision:

```bash
dotnet build src/ObsWebSocket.Core -t:RefreshObsProtocol -p:ObsProtocolCommit=<upstream-sha>
```

That fetches exactly that commit, re-pins the lock and regenerates. Commit the generated diff along
with `protocol.json` and `protocol.lock.json`, and run the integration tests
against a live OBS before opening the pull request: a refresh is the change
most likely to alter a field's order, width or nullability, and that is not visible to the compiler.

## The settings of sources and filters

The protocol does not describe the settings of inputs, filters, transitions, outputs and stream services.
`obs-settings.json` does: their kinds, keys, types, defaults and ranges, as the source of OBS has them at the commit
it names. The types in `ObsWebSocket.Core.Settings` are generated from it. After a change to the file, regenerate:

```bash
dotnet build src/ObsWebSocket.Core -p:ObsCodegenForceRegeneration=true
```

`ObsWebSocket.SourceAudit` compares the file with the source of OBS and reports kinds and settings that are missing or
gone, and types, defaults and ranges that differ. Run it after moving to a newer OBS. What is left out on purpose stands
in `ignored` and `unmodeled`, with the reason. The integration tests compare the defaults with a running OBS as well.

## Checking the hand-written types

`protocol.json` describes 14 array fields only as `Array<Object>`; their shape exists only in the C++ code of
obs-websocket. `ObsWebSocket.SourceAudit` compares our types with those sources and reports fields that are missing,
unused or too narrow. It needs a clone of obs-studio with its submodules, and exits non-zero when anything is off:

```bash
dotnet run --project tools/ObsWebSocket.SourceAudit -- obs-settings.json /path/to/obs-studio
```

## Tests

- Name tests `{Method}_{Scenario}_{ExpectedResult}`.
- Prefer the purpose-built MSTest assertions (`Assert.HasCount`, `Assert.Contains`,
  `Assert.AreSequenceEqual`) over hand-rolled equality checks; the analyzers will point you at them.
- No `Thread.Sleep`. Use `TaskCompletionSource`, channels, or a fake clock.
- New behaviour needs a test. Bug fixes need a test that fails before the fix.

## Commits and pull requests

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/):

```
fix(webhooks): reject a signature computed over the decoded body
```

Keep the subject under 50 characters and in the imperative mood. Add a body only when the reason for
the change would not be obvious to the next reader. Explain *why*, not *what*.

One logical change per commit. Rebase rather than merge when updating a branch.

## Code of conduct

This project follows the [Contributor Covenant](CODE_OF_CONDUCT.md). By participating you are
expected to uphold it.

## Reporting security issues

Please do not open a public issue. See [SECURITY.md](SECURITY.md).
