using System.Text.Json;
using System.Text.Json.Serialization;

namespace Powerlifting.Core;

/// <summary>JSON settings shared by the importer (writes performance.json) and the website (reads it).</summary>
public static class PerformanceJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
