using System.Text.Json;

namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>A member of an enum of the protocol.</summary>
/// <param name="EnumIdentifier">Its name.</param>
/// <param name="EnumValue">Its value: a number, an expression such as <c>(1 &lt;&lt; 2)</c>, or a text.</param>
/// <param name="Description">What it means.</param>
/// <param name="RpcVersion">The RPC version it belongs to.</param>
/// <param name="InitialVersion">The first version of obs-websocket with it.</param>
/// <param name="Deprecated">Whether it is deprecated.</param>
internal sealed record EnumMemberDefinition(
    string EnumIdentifier,
    JsonElement EnumValue,
    string Description,
    int RpcVersion,
    string InitialVersion,
    bool Deprecated
)
{
    /// <summary>Gets the value as the protocol writes it.</summary>
    public string ValueText => EnumValue.ToString();
}
