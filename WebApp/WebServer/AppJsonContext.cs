using System.Text.Json;
using System.Text.Json.Serialization;

namespace DoW4CastTool.WebServer;

/// <summary>
/// JSON serialization code generated at build time, required by Native AOT.
/// Every type sent or received through the API, or read from the content folder, must be listed here.
/// Web defaults (camelCase, case-insensitive), also used for the stored files.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, WriteIndented = true)]
[JsonSerializable(typeof(List<MatchData>))]
[JsonSerializable(typeof(ContentCatalog))]
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(List<GameModeInfo>))]
[JsonSerializable(typeof(MapInfo))]
[JsonSerializable(typeof(NamesFile))]
[JsonSerializable(typeof(OverlayMessage))]
internal partial class AppJsonContext : JsonSerializerContext
{
}
