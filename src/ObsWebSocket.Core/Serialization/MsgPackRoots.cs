using System.Text.Json;
using MessagePack;

namespace ObsWebSocket.Core.Serialization;

/// <summary>
/// A collection the protocol hands over whole, outside any generated record, so the source
/// generator would not otherwise build its formatter for the AOT chain.
/// </summary>
[MessagePackSerializable(typeof(Dictionary<string, JsonElement>))]
[MessagePackSerializable(typeof(List<JsonElement>))]
internal sealed partial class MsgPackRoots;
