using System.Text.Json.Serialization;

namespace DynamicNotch.Services;

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(OpenMeteoResponse))]
internal partial class AppJsonContext : JsonSerializerContext;
