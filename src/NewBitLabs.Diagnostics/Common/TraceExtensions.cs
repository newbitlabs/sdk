using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace System.Diagnostics;

/// <summary>
/// Provides chaining tag, link and status members for an <see cref="Activity"/>, doing nothing on <see langword="null"/>.
/// </summary>
/// <remarks>
/// A <see cref="string"/>, <see cref="bool"/>, <see cref="long"/> or <see cref="double"/> tag is kept as is; smaller
/// numbers, and arrays of them, widen to <see cref="long"/> or <see cref="double"/>, except a <see cref="byte"/> array,
/// kept as bytes. A <see cref="char"/> or <see cref="ulong"/>,
/// and any other <see cref="IFormattable"/> with its optional format, is formatted with the invariant culture; a date or
/// time without a format is formatted with <c>"O"</c>, ISO 8601. Any other value is the caller's to format or serialize
/// with <c>WithTagJson</c>.
/// </remarks>
public static class TraceExtensions
{
    private const string reflectionTrimming = "Serializes T through reflection; use a JsonTypeInfo<T> overload when trimming.";
    private const string reflectionAot = "Serializes T through reflection; use a JsonTypeInfo<T> overload with native AOT.";

    /// <param name="activity">The activity, or <see langword="null"/> when it was not created.</param>
    extension(Activity? activity)
    {
        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/>.
        /// </summary>
        [OverloadResolutionPriority(1)]
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTag(string key, string? value)
        {
            return activity?.AddTag(key, value);
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/>.
        /// </summary>
        [OverloadResolutionPriority(1)]
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTag(string key, bool? value)
        {
            return activity?.AddTag(key, value);
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/>.
        /// </summary>
        [OverloadResolutionPriority(1)]
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTag(string key, long? value)
        {
            return activity?.AddTag(key, value);
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/>.
        /// </summary>
        [OverloadResolutionPriority(1)]
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTag(string key, double? value)
        {
            return activity?.AddTag(key, value);
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/>.
        /// </summary>
        [OverloadResolutionPriority(1)]
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTag(string key, char? value)
        {
            return activity?.AddTag(key, value?.ToString());
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/>.
        /// </summary>
        [OverloadResolutionPriority(1)]
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTag(string key, ulong? value)
        {
            return activity?.AddTag(key, value?.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/> formatted with <paramref name="format"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTag<T>(string key, T? value, string? format = null) where T : IFormattable
        {
            return activity?.AddTag(key, Format(value, format));
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/> formatted with <paramref name="format"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTag<T>(string key, T? value, string? format = null) where T : struct, IFormattable
        {
            return activity?.AddTag(key, value is { } some ? Format(some, format) : null);
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<string?> values)
        {
            return activity?.AddTag(key, values.ToArray());
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<bool> values)
        {
            return activity?.AddTag(key, values.ToArray());
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<int> values)
        {
            return activity?.AddTag(key, values.ToArray());
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<long> values)
        {
            return activity?.AddTag(key, values.ToArray());
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<double> values)
        {
            return activity?.AddTag(key, values.ToArray());
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="values"/> as a <see cref="byte"/> array.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<byte> values)
        {
            return activity?.AddTag(key, values.ToArray());
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>, widened to <see cref="long"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<sbyte> values)
        {
            return activity?.AddTag(key, Widen<sbyte, long>(values));
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>, widened to <see cref="long"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<short> values)
        {
            return activity?.AddTag(key, Widen<short, long>(values));
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>, widened to <see cref="long"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<ushort> values)
        {
            return activity?.AddTag(key, Widen<ushort, long>(values));
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>, widened to <see cref="long"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<uint> values)
        {
            return activity?.AddTag(key, Widen<uint, long>(values));
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>, widened to <see cref="double"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags(string key, ReadOnlySpan<float> values)
        {
            return activity?.AddTag(key, Widen<float, double>(values));
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with an array of <paramref name="values"/>, each formatted with
        /// <paramref name="format"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTags<T>(string key, ReadOnlySpan<T> values, string? format = null) where T : IFormattable
        {
            if (activity is null)
            {
                return null;
            }

            var formatted = new string?[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                formatted[i] = Format(values[i], format);
            }

            return activity.AddTag(key, formatted);
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/> serialized to JSON with <paramref name="jsonTypeInfo"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithTagJson<T>(string key, T value, JsonTypeInfo<T> jsonTypeInfo)
        {
            return activity?.AddTag(key, JsonSerializer.Serialize(value, jsonTypeInfo));
        }

        /// <summary>
        /// Adds the tag <paramref name="key"/> with <paramref name="value"/> serialized to JSON with <paramref name="jsonOptions"/>,
        /// <see cref="JsonSerializerOptions.Web"/> by default.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        [RequiresUnreferencedCode(reflectionTrimming)]
        [RequiresDynamicCode(reflectionAot)]
        public Activity? WithTagJson<T>(string key, T? value, JsonSerializerOptions? jsonOptions = null)
        {
            return activity?.AddTag(key, JsonSerializer.Serialize(value, jsonOptions ?? JsonSerializerOptions.Web));
        }

        /// <summary>
        /// Adds a link to the span <paramref name="context"/>, such as one from another trace; nothing when
        /// <paramref name="context"/> is <see langword="default"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithLink(ActivityContext context)
        {
            return context == default ? activity : activity?.AddLink(new(context));
        }

        /// <summary>
        /// Sets the activity's status to <see cref="ActivityStatusCode.Ok"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithStatusOk()
        {
            return activity?.SetStatus(ActivityStatusCode.Ok);
        }

        /// <summary>
        /// Sets the activity's status to <see cref="ActivityStatusCode.Error"/> with <paramref name="description"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithStatusError(string? description = null)
        {
            return activity?.SetStatus(ActivityStatusCode.Error, description);
        }

        /// <summary>
        /// Sets the activity's status to <paramref name="status"/>; <paramref name="description"/> is kept only for
        /// <see cref="ActivityStatusCode.Error"/>.
        /// </summary>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithStatus(ActivityStatusCode status, string? description = null)
        {
            return activity?.SetStatus(status, description);
        }
    }

    private static string? Format<T>(T? value, string? format) where T : IFormattable
    {
        format ??= value is DateTime or DateTimeOffset or DateOnly or TimeOnly ? "O" : null;

        return value?.ToString(format, CultureInfo.InvariantCulture);
    }

    private static TTo[] Widen<TFrom, TTo>(ReadOnlySpan<TFrom> values) where TFrom : INumberBase<TFrom> where TTo : INumberBase<TTo>
    {
        var widened = new TTo[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            widened[i] = TTo.CreateTruncating(values[i]);
        }

        return widened;
    }
}
