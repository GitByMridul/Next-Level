using System.Text.Json;
using System.Text.Json.Serialization;

namespace NextLevel.Api.Tests.Support;

/// <summary>Same JSON settings as the API (camelCase + enums as strings).</summary>
public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}
