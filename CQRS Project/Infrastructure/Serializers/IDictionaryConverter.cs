using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nodi.Shared.Infrastructure.Serializers;

public sealed class IDictionaryConverter<T> : JsonConverter<IDictionary<T, T>> where T : notnull
{
    public override IDictionary<T, T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var dictionary = JsonSerializer.Deserialize<Dictionary<T, T>>(ref reader, options);
        return dictionary ?? new Dictionary<T, T>();
    }

    public override void Write(Utf8JsonWriter writer, IDictionary<T, T> value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, value.ToList(), options);
    }
}