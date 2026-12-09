using System.Text.Json;
using System.Text.Json.Serialization;

namespace BigDataCloud.Models;

/// <summary>
/// Reads <c>subnets</c> arrays from network-by-cidr.
/// Live responses use objects. The shared synthetic fixture uses a placeholder string
/// for the recursive tree, which the API does not currently populate.
/// </summary>
internal sealed class CidrSubnetListConverter : JsonConverter<List<CidrNetwork>?>
{
    /// <inheritdoc />
    public override List<CidrNetwork>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType != JsonTokenType.StartArray)
            throw new JsonException("Expected an array of subnets.");

        var list = new List<CidrNetwork>();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndArray)
                return list;

            if (reader.TokenType == JsonTokenType.StartObject)
            {
                var item = JsonSerializer.Deserialize<CidrNetwork>(ref reader, options);
                if (item is not null)
                    list.Add(item);
            }
            else
            {
                reader.Skip();
            }
        }

        throw new JsonException("Unclosed subnet array.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, List<CidrNetwork>? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartArray();
        foreach (var item in value)
            JsonSerializer.Serialize(writer, item, options);
        writer.WriteEndArray();
    }
}
