using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace NewBitLabs.Primitives.Serialization.Json;

/// <summary>
/// Serializes a <see cref="Result{T}"/> as an object with one key: <c>{"ok": value}</c> or <c>{"er": problem}</c>.
/// </summary>
/// <remarks>
/// Reading requires exactly one key: <c>ok</c> with a value <typeparamref name="T"/> reads (<c>null</c> only for a
/// <typeparamref name="T"/> that reads it, such as <see cref="None"/> or <see cref="Option{T}"/>), or <c>er</c> with a
/// problem. Keys match in any case with <see cref="JsonSerializerOptions.PropertyNameCaseInsensitive"/>. Anything else
/// throws a <see cref="JsonException"/>. A <c>default</c> result is written as <c>er</c> with
/// <see cref="Problem.Uninitialized"/>.
/// </remarks>
/// <typeparam name="T">The type of the ok value.</typeparam>
public sealed class ResultJsonConverter<T> : JsonConverter<Result<T>> where T : notnull
{
    private const string okKey = "ok";
    private const string erKey = "er";

    /// <inheritdoc/>
    public override Result<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected an object with a single '{okKey}' or '{erKey}' key.");
        }
        if (!reader.Read() || reader.TokenType != JsonTokenType.PropertyName)
        {
            throw new JsonException($"Expected a single '{okKey}' or '{erKey}' key, found an empty object.");
        }

        var comparison = options.PropertyNameCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var key = reader.GetString();
        Result<T> result;
        if (string.Equals(key, okKey, comparison))
        {
            reader.Read();
            var value = JsonSerializer.Deserialize(ref reader, TypeInfo<T>(options))
                ?? throw new JsonException($"'{okKey}' must not be null.");
            result = new Some<T>(value);
        }
        else if (string.Equals(key, erKey, comparison))
        {
            reader.Read();
            var problem = JsonSerializer.Deserialize(ref reader, TypeInfo<Problem>(options))
                ?? throw new JsonException($"'{erKey}' must not be null.");
            result = problem;
        }
        else
        {
            throw new JsonException($"Unknown key '{key}'. Expected '{okKey}' or '{erKey}'.");
        }

        if (!reader.Read() || reader.TokenType != JsonTokenType.EndObject)
        {
            throw new JsonException($"Expected exactly one key, '{okKey}' or '{erKey}'.");
        }

        return result;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Result<T> value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        if (value.IsOk(out var ok, out var problem))
        {
            writer.WritePropertyName(okKey);
            JsonSerializer.Serialize(writer, ok, TypeInfo<T>(options));
        }
        else
        {
            writer.WritePropertyName(erKey);
            JsonSerializer.Serialize(writer, problem, TypeInfo<Problem>(options));
        }

        writer.WriteEndObject();
    }

    private static JsonTypeInfo<TValue> TypeInfo<TValue>(JsonSerializerOptions options)
    {
        return (JsonTypeInfo<TValue>)options.GetTypeInfo(typeof(TValue));
    }
}
