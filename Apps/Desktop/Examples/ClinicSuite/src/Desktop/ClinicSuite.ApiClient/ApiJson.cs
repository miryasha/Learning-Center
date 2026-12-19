using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClinicSuite.ApiClient;

/// <summary>The same JSON settings as the server: camelCase names, enums as their names ("Booked").</summary>
public static class ApiJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}
