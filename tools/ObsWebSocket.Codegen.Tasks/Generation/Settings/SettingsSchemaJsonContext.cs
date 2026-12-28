using System.Text.Json;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>Reads <see cref="SettingsSchema"/>, and refuses a key it does not know.</summary>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Strict,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true
)]
[JsonSerializable(typeof(SettingsSchema))]
internal sealed partial class SettingsSchemaJsonContext : JsonSerializerContext;
