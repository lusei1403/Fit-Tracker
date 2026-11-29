using System.Text.Json;
using System.Text.Json.Serialization;

namespace FitnessTracker.Core.Services;

public static class JsonDefaults
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };
}
