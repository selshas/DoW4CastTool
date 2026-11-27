using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// Writes map data as a mapData.json, in the content's layout: one key per line (1 space indent), values compact,
/// and arrays of objects (the points) one object per line (2 spaces). UTF-8 without BOM, LF line endings, names unescaped (e.g. Korean).
/// </summary>
public static class MapDataWriter
{
    private static readonly JsonSerializerOptions options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Names as they are, not \u escaped. The file is not embedded in HTML.
        TypeInfoResolver = MapDataJsonContext.Default,
    };

    /// <summary>
    /// Writes the map data to the file, replacing it at once: written to a temporary file first, so a failure leaves the file as it was.
    /// </summary>
    public static void Write(MapData data, string path)
    {
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, Format(data), new UTF8Encoding(false));
        File.Move(temporaryPath, path, overwrite: true);

        return;
    }

    /// <summary>
    /// Returns the map data's JSON text in the content's layout. The keys and their order come from the map data itself.
    /// </summary>
    private static string Format(MapData data)
    {
        var json = JsonSerializer.Serialize(data, options.GetTypeInfo(typeof(MapData)));
        var lines = JsonDocument.Parse(json).RootElement
            .EnumerateObject()
            .Select(property => $" \"{property.Name}\":{FormatValue(property.Value)}");

        return "{\n" + string.Join(",\n", lines) + "\n}\n";
    }

    /// <summary>
    /// Returns a value compact, or an array of objects with one object per line.
    /// </summary>
    private static string FormatValue(JsonElement value)
    {
        var arrayOfObjects = (value.ValueKind == JsonValueKind.Array) && value.EnumerateArray().Any(item => item.ValueKind == JsonValueKind.Object);
        if (!arrayOfObjects)
            return value.GetRawText();

        var items = value.EnumerateArray().Select(item => "  " + item.GetRawText());

        return "[\n" + string.Join(",\n", items) + "\n ]";
    }
}
