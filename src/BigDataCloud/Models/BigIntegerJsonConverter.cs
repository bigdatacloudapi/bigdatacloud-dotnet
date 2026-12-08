using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BigDataCloud.Models;

/// <summary>
/// Reads an address count that may be a 128-bit integer. The exact decimal text is preserved.
/// A missing value stays null. This converter is not used for a missing property.
/// </summary>
internal sealed class BigIntegerJsonConverter : JsonConverter<BigInteger>
{
    /// <inheritdoc />
    public override BigInteger Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var text = reader.GetString();
            if (string.IsNullOrEmpty(text)
                || !BigInteger.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
            {
                throw new JsonException("Address count was not an integer.");
            }

            return parsed;
        }

        if (reader.TokenType != JsonTokenType.Number)
            throw new JsonException("Address count was not an integer.");

        var raw = Encoding.UTF8.GetString(reader.ValueSpan);
        if (!BigInteger.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
            throw new JsonException("Address count was not an integer.");

        return value;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, BigInteger value, JsonSerializerOptions options) =>
        writer.WriteRawValue(value.ToString(CultureInfo.InvariantCulture));
}
