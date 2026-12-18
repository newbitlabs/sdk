using System.Text.Json;
using System.Text.Json.Serialization;

namespace NewBitLabs.Primitives.Serialization.Json;

/// <summary>
/// Serializes <see cref="None"/> as <c>null</c>; reading anything else throws a <see cref="JsonException"/>.
/// </summary>
public sealed class NoneJsonConverter : JsonConverter<None>
{
    /// <inheritdoc/>
    public override bool HandleNull => true;

    /// <inheritdoc/>
    public override None Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType == JsonTokenType.Null ? None.Value : throw new JsonException("Expected null for None.");
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, None value, JsonSerializerOptions options)
    {
        writer.WriteNullValue();
    }
}
