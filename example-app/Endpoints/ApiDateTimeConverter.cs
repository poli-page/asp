using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PoliPage.AspNetCore.ExampleApp.Endpoints;

// Writes a timestamp as the Poli Page API does: UTC, milliseconds and a Z, not .NET's +00:00.
internal sealed class ApiDateTimeConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTimeOffset();

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture));
}
