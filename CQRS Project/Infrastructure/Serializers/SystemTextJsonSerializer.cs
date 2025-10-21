using System.Text.Json;
using System.Text.Json.Serialization;
using JorgeSerrano.Json;
using Nodi.Shared.Abstractions.Serializers;

namespace Nodi.Shared.Infrastructure.Serializers;

public class SystemTextJsonSerializer : IJsonSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = new JsonSnakeCaseNamingPolicy(),
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    public T Deserialize<T>(string value) => JsonSerializer.Deserialize<T>(value, Options);

    public object Deserialize(string value, Type type) => JsonSerializer.Deserialize(value, type, Options);
}