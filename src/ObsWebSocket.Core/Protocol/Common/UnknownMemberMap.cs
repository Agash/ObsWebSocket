using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A map of nothing but unknown members, which gives them a form of their own to convert from and to.</summary>
[MessagePackObject(keyAsPropertyName: true)]
internal sealed class UnknownMemberMap
{
    public MessagePackUnknownMembers? Members { get; set; }
}
