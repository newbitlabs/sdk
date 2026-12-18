using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace NewBitLabs.Primitives.Serialization.Json;

/// <summary>
/// Serializes an <see cref="Option{T}"/> as its value, or <c>null</c> when empty.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
public sealed class OptionJsonConverter<T> : JsonConverter<Option<T>> where T : notnull
{
    /// <inheritdoc/>
    public override bool HandleNull => true;

    /// <inheritdoc/>
    public override Option<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType == JsonTokenType.Null ? None.Value : JsonSerializer.Deserialize(ref reader, TypeInfo(options));
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Option<T> value, JsonSerializerOptions options)
    {
        if (value.IsSome(out var some))
        {
            JsonSerializer.Serialize(writer, some, TypeInfo(options));
        }
        else
        {
            writer.WriteNullValue();
        }
    }

    private static JsonTypeInfo<T> TypeInfo(JsonSerializerOptions options)
    {
        return (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
    }
}
