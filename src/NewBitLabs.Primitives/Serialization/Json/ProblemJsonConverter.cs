using System.Text.Json;
using System.Text.Json.Serialization;

namespace NewBitLabs.Primitives.Serialization.Json;

/// <summary>
/// Serializes a <see cref="Problem"/> as <c>type</c>, <c>status</c>, <c>title</c>, <c>detail</c> and each
/// <see cref="Problem.Extensions"/> entry as a top-level member. <see cref="Problem.Exception"/> is not serialized.
/// </summary>
/// <remarks>
/// <c>null</c> members are not written. Reading requires <c>type</c>; a member matching <c>type</c>, <c>status</c>,
/// <c>title</c> or <c>detail</c> only in case throws a <see cref="JsonException"/> when the options are case-sensitive,
/// and a repeated member does with <see cref="JsonSerializerOptions.AllowDuplicateProperties"/> <see langword="false"/>;
/// any other unknown member becomes an extension.
/// </remarks>
public sealed class ProblemJsonConverter : JsonConverter<Problem>
{
    private const string typeKey = "type";
    private const string statusKey = "status";
    private const string titleKey = "title";
    private const string detailKey = "detail";

    /// <inheritdoc/>
    public override Problem Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Expected a problem object.");
        }

        var comparison = options.PropertyNameCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string? type = null;
        int? status = null;
        string? title = null;
        string? detail = null;
        var extensions = ImmutableDictionary.CreateBuilder<string, JsonElement>();
        var read = options.AllowDuplicateProperties ? null : new HashSet<string>();

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var key = reader.GetString()!;
            reader.Read();

            var member = Member(key, comparison);
            if (read is not null && !read.Add(member ?? key))
            {
                throw new JsonException($"The member '{key}' is repeated.");
            }

            switch (member)
            {
                case typeKey: type = reader.GetString(); break;
                case statusKey: status = reader.TokenType == JsonTokenType.Null ? null : reader.GetInt32(); break;
                case titleKey: title = reader.GetString(); break;
                case detailKey: detail = reader.GetString(); break;
                default:
                    if (Problem.IsMember(key)) throw new JsonException($"The member '{key}' collides with a problem member.");
                    extensions[key] = JsonElement.ParseValue(ref reader);
                    break;
            }
        }

        if (reader.TokenType != JsonTokenType.EndObject)
        {
            throw new JsonException("Expected the end of the problem object.");
        }

        return new Problem
        {
            Type = type ?? throw new JsonException($"A problem requires '{typeKey}'."),
            Status = status,
            Title = title,
            Detail = detail,
            Extensions = extensions.ToImmutable(),
        };
    }

    private static string? Member(string key, StringComparison comparison)
    {
        if (string.Equals(key, typeKey, comparison)) return typeKey;
        if (string.Equals(key, statusKey, comparison)) return statusKey;
        if (string.Equals(key, titleKey, comparison)) return titleKey;
        if (string.Equals(key, detailKey, comparison)) return detailKey;
        return null;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Problem value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        writer.WriteString(typeKey, value.Type);
        if (value.Status is { } status) writer.WriteNumber(statusKey, status);
        if (value.Title is { } title) writer.WriteString(titleKey, title);
        if (value.Detail is { } detail) writer.WriteString(detailKey, detail);

        foreach (var (key, element) in value.Extensions)
        {
            writer.WritePropertyName(key);
            element.WriteTo(writer);
        }

        writer.WriteEndObject();
    }
}
