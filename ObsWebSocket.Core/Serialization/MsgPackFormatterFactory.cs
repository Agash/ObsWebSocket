using System.Text.Json;
using MessagePack;
using ObsWebSocket.Core.Protocol.Common;
using SerializerFoundation;

namespace ObsWebSocket.Core.Serialization;

/// <summary>
/// Serves the formatters the generated ones cannot: <see cref="JsonElement"/> values, which carry
/// the protocol's untyped fields, and the hand-written stubs, which read through their JSON
/// contract so that keys they do not declare land in their extension data, as on the JSON transport.
/// </summary>
/// <remarks>
/// Every stub is listed in its bare and its list form together: registering the bare stub and
/// forgetting the list made a response unreadable over MessagePack while JSON read it fine. Every
/// instantiation is written out, so nothing here needs reflection.
/// </remarks>
internal sealed partial class MsgPackFormatterFactory : MessagePackFormatterFactory
{
    public static readonly MsgPackFormatterFactory Instance = new();

    private MsgPackFormatterFactory() { }

    /// <inheritdoc/>
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type) =>
        type == typeof(JsonElement) ? new JsonElementFormatter<TWriteBuffer, TReadBuffer>()
        : type == typeof(JsonElement?)
            ? new NullableJsonElementFormatter<TWriteBuffer, TReadBuffer>()
        : Stub<TWriteBuffer, TReadBuffer, SceneStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, SceneItemStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, SceneItemTransformStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, SceneItemTransformPatchStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, FilterStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, InputStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, InputVolumeMeterStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, SceneItemOrderStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, TransitionStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, OutputStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, MonitorStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, PropertyItemStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, CanvasStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, CanvasFlagsStub>(type)
            ?? Stub<TWriteBuffer, TReadBuffer, CanvasVideoSettingsStub>(type);

    private static object? Stub<TWriteBuffer, TReadBuffer, T>(Type type)
        where TWriteBuffer : struct, IWriteBuffer, allows ref struct
        where TReadBuffer : struct, IReadBuffer, allows ref struct
        where T : class =>
        type == typeof(T) ? new JsonBridgeFormatter<TWriteBuffer, TReadBuffer, T>()
        : type == typeof(List<T>) ? new JsonBridgeFormatter<TWriteBuffer, TReadBuffer, List<T>>()
        : null;
}

/// <summary>
/// A collection the protocol hands over whole, outside any generated record, so the source
/// generator would not otherwise build its formatter for the AOT chain.
/// </summary>
[MessagePackSerializable(typeof(List<JsonElement>))]
internal sealed partial class MsgPackRoots;
