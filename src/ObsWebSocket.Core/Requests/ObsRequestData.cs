using System.Text.Json;
using MessagePack;

namespace ObsWebSocket.Core.Requests;

/// <summary>The data of a request, written in the format of the connection it goes out on.</summary>
internal abstract class ObsRequestData
{
    public abstract void Write(Utf8JsonWriter writer);

    public abstract void Write(ref MessagePackWriter writer);
}
