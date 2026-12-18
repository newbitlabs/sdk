using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using NewBitLabs.Primitives.Common;
using NewBitLabs.Primitives.Serialization.Json;

namespace NewBitLabs.Primitives;

/// <summary>
/// Problem details after <see href="https://www.rfc-editor.org/rfc/rfc9457">RFC 9457</see>: a <see cref="Type"/>, an
/// optional <see cref="Status"/>, <see cref="Title"/>, <see cref="Detail"/> and <see cref="Extensions"/>, and the
/// <see cref="Exception"/> that caused it, which is not serialized.
/// </summary>
/// <remarks>
/// Two problems are equal if they have the same <see cref="Type"/>.
/// </remarks>
[DebuggerDisplay("{Type}")]
[JsonConverter(typeof(ProblemJsonConverter))]
public sealed record Problem
{
    private static readonly string[] members = ["type", "status", "title", "detail"];

    /// <summary>
    /// The unique type of the problem, such as <c>NotFound</c>.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// The HTTP status code (<see href="https://www.rfc-editor.org/rfc/rfc9110#section-15">RFC 9110</see>)
    /// generated for this occurrence of the problem.
    /// </summary>
    public int? Status { get; init; }

    /// <summary>
    /// A short, human-readable summary of the problem type. It SHOULD NOT change
    /// from occurrence to occurrence of the problem.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// A human-readable explanation specific to this occurrence of the problem.
    /// </summary>
    public string? Detail { get; init; }

    /// <summary>
    /// <see href="https://www.rfc-editor.org/rfc/rfc9457#section-3.2">Extension members</see>,
    /// serialized as top-level members next to <c>type</c>, <c>status</c>, <c>title</c> and <c>detail</c>.
    /// </summary>
    /// <remarks>
    /// Never <see langword="null"/>. Apps add typed accessors with <c>extension(Problem)</c> blocks.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A key is <c>type</c>, <c>status</c>, <c>title</c> or <c>detail</c>, in any case.</exception>
    public ImmutableDictionary<string, JsonElement> Extensions
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            foreach (var key in value.Keys)
            {
                if (IsMember(key))
                {
                    throw new ArgumentException($"The extension '{key}' collides with a problem member.", nameof(value));
                }
            }

            field = value;
        }
    } = ImmutableDictionary<string, JsonElement>.Empty;

    /// <summary>
    /// The exception that caused this problem if any. Not serialized.
    /// </summary>
    public Exception? Exception { get; init; }

    /// <summary>
    /// The problem of a <c>default</c> <see cref="Result{T}"/>, which holds neither case.
    /// </summary>
    public static Problem Uninitialized { get; } = New("Uninitialized", 500, "The result was not initialized.");

    internal static bool IsMember(string key)
    {
        return members.Contains(key, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        var text = new StringBuilder(Type);
        if (Status is { } status)
        {
            text.Append(" (").Append(status).Append(')');
        }
        if (Title is null && Detail is null)
        {
            return text.ToString();
        }

        text.Append(": ").Append(Title);
        if (Title is not null && Detail is not null)
        {
            text.Append(Title.EndsWith('.') ? " " : ". ");
        }
        return text.Append(Detail).ToString();
    }

    /// <summary>
    /// A copy with the extension <paramref name="key"/> set to <paramref name="value"/>.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <c>type</c>, <c>status</c>, <c>title</c> or <c>detail</c>, in any case.</exception>
    public Problem WithExtension(string key, JsonElement value)
    {
        return this with { Extensions = Extensions.SetItem(key, value) };
    }

    /// <summary>
    /// A copy with the extension <paramref name="key"/> set to <paramref name="value"/> serialized with <paramref name="jsonTypeInfo"/>.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <c>type</c>, <c>status</c>, <c>title</c> or <c>detail</c>, in any case.</exception>
    public Problem WithExtension<T>(string key, T value, JsonTypeInfo<T> jsonTypeInfo)
    {
        return WithExtension(key, JsonSerializer.SerializeToElement(value, jsonTypeInfo));
    }

    /// <summary>
    /// A copy with the extension <paramref name="key"/> set to <paramref name="value"/> serialized with <paramref name="options"/>, or the defaults.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <c>type</c>, <c>status</c>, <c>title</c> or <c>detail</c>, in any case.</exception>
    [RequiresUnreferencedCode("Serializes T through reflection; use the JsonTypeInfo<T> overload when trimming.")]
    [RequiresDynamicCode("Serializes T through reflection; use the JsonTypeInfo<T> overload with native AOT.")]
    public Problem WithExtension<T>(string key, T value, JsonSerializerOptions? options = null)
    {
        return WithExtension(key, JsonSerializer.SerializeToElement(value, options));
    }

    /// <summary>
    /// A copy with each of <paramref name="extensions"/> set, the last value winning for a repeated key.
    /// </summary>
    /// <exception cref="ArgumentException">A key is <c>type</c>, <c>status</c>, <c>title</c> or <c>detail</c>, in any case.</exception>
    public Problem WithExtensions(params ReadOnlySpan<(string Key, JsonElement Value)> extensions)
    {
        var builder = Extensions.ToBuilder();
        foreach (var (key, value) in extensions)
        {
            builder[key] = value;
        }

        return this with { Extensions = builder.ToImmutable() };
    }

    /// <summary>
    /// <see langword="true"/> when the problem equals, by <see cref="Type"/>, any of <paramref name="problems"/>.
    /// </summary>
    public bool Is(params ReadOnlySpan<Problem> problems)
    {
        return problems.Contains(this);
    }

    /// <summary>
    /// <see langword="true"/> when <see cref="Exception"/> is a <typeparamref name="TException"/>.
    /// </summary>
    public bool Is<TException>() where TException : Exception
    {
        return Exception is TException;
    }

    /// <summary>
    /// Records the problem on <see cref="Activity.Current"/> as an <c>exception</c> event with <paramref name="tags"/> at
    /// <paramref name="timestamp"/>, as <c>WithProblem</c> does; returns the problem.
    /// </summary>
    /// <remarks>
    /// <paramref name="setError"/>, by default when <see cref="Status"/> is 500 and up, also sets
    /// the span's status to <see cref="ActivityStatusCode.Error"/> and counts the problem in <see cref="Metrics"/>;
    /// <see langword="false"/> records nothing.
    /// </remarks>
    public Problem AddToSpan(bool? setError = null, in TagList tags = default, DateTimeOffset timestamp = default)
    {
        return AddToSpan(Activity.Current, setError, tags, timestamp);
    }

    /// <summary>
    /// Records the problem on <paramref name="activity"/> as an <c>exception</c> event with <paramref name="tags"/> at
    /// <paramref name="timestamp"/>, as <c>WithProblem</c> does; returns the problem.
    /// </summary>
    /// <remarks>
    /// <paramref name="setError"/>, by default when <see cref="Status"/> is 500 and up, also sets
    /// the span's status to <see cref="ActivityStatusCode.Error"/> and counts the problem in <see cref="Metrics"/>,
    /// even when <paramref name="activity"/> is <see langword="null"/>; <see langword="false"/> records nothing.
    /// </remarks>
    public Problem AddToSpan(Activity? activity, bool? setError = null, in TagList tags = default, DateTimeOffset timestamp = default)
    {
        activity.WithProblem(this, setError, tags, timestamp);

        return this;
    }

    /// <inheritdoc/>
    public bool Equals(Problem? other)
    {
        return Type == other?.Type;
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return HashCode.Combine(Type);
    }

    /// <summary>
    /// The problem of <paramref name="ex"/>; a <see cref="ProblemException"/>'s problem as is.
    /// </summary>
    public static implicit operator Problem(Exception ex) => New(ex);

    /// <summary>
    /// A new <see cref="Problem"/>.
    /// </summary>
    /// <param name="type">The unique type of the problem, such as <c>NotFound</c>.</param>
    /// <param name="status">The HTTP status code (<see href="https://www.rfc-editor.org/rfc/rfc9110#section-15">RFC 9110</see>) generated for this occurrence of the problem.</param>
    /// <param name="title">A short, human-readable summary of the problem type. It SHOULD NOT change from occurrence to occurrence of the problem.</param>
    /// <param name="detail">A human-readable explanation specific to this occurrence of the problem.</param>
    /// <param name="exception">The exception that caused this problem if any.</param>
    public static Problem New(
        string type,
        int? status = null,
        string? title = null,
        string? detail = null,
        Exception? exception = null)
    {
        ArgumentNullException.ThrowIfNull(type);
        return new() { Type = type, Status = status, Title = title, Detail = detail, Exception = exception };
    }

    /// <summary>
    /// The problem of <paramref name="ex"/>: its type's name, from <see cref="System.Type.ToString"/>, as type and its
    /// message as detail; a <see cref="ProblemException"/>'s problem as is.
    /// </summary>
    public static Problem New(Exception ex)
    {
        ArgumentNullException.ThrowIfNull(ex);
        if (ex is ProblemException { Problem: var problem })
        {
            return problem;
        }
        return new() { Type = ex.GetType().ToString(), Detail = ex.Message, Exception = ex };
    }
}
