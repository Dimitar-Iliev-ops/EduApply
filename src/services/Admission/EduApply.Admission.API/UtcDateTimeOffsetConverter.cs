using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace EduApply.Admission.API;
public sealed class UtcDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String) throw new JsonException("A UTC timestamp string is required.");
        var text=reader.GetString();
        if (text is null || !(text.EndsWith('Z') || text.EndsWith("+00:00",StringComparison.Ordinal))
            || !DateTimeOffset.TryParse(text,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var value) || value.Offset!=TimeSpan.Zero)
            throw new JsonException("An explicit UTC ISO timestamp ending in Z or +00:00 is required.");
        return value;
    }
    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToUniversalTime());
}
