using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace NewBitLabs.Diagnostics;

/// <summary>
/// Logs to one category through <c>Trace</c> to <c>Fatal</c>. A derived type may also declare
/// <see cref="LoggerMessageAttribute"/> methods against a field of its own holding <see cref="CreateLogger"/>.
/// </summary>
[SuppressMessage("Usage", "CA2254", Justification = "Forwards the caller's template.")]
public abstract class LogSource
{
    private const string originalFormat = "{OriginalFormat}";
    private const string experimental = "NBLDIAG001";
    private const string experimentalUrl = "https://github.com/newbitlabs/sdk/blob/main/src/NewBitLabs.Diagnostics/README.md#nbldiag001";

    private static ILoggerFactory factory = NullLoggerFactory.Instance;
    private static readonly ConcurrentDictionary<string, CurrentLogger> loggers = new();

    /// <param name="category">The logger's category.</param>
    protected LogSource(string category)
    {
        Logger = CreateLogger(category);
    }

    private ILogger Logger { get; }

    /// <summary>
    /// Logs <paramref name="message"/> at <see cref="LogLevel.Trace"/>.
    /// </summary>
    [Experimental(experimental, UrlFormat = experimentalUrl)]
    public void Trace([InterpolatedStringHandlerArgument("")] ref Message<TraceLevel> message) => message.Write(Logger, null);

    /// <summary>
    /// Logs <paramref name="message"/> with <paramref name="args"/> at <see cref="LogLevel.Trace"/>.
    /// </summary>
    public void Trace(string message, params object?[] args) => Logger.Log(LogLevel.Trace, message, args);

    /// <summary>
    /// Logs <paramref name="message"/> at <see cref="LogLevel.Debug"/>.
    /// </summary>
    [Experimental(experimental, UrlFormat = experimentalUrl)]
    public void Debug([InterpolatedStringHandlerArgument("")] ref Message<DebugLevel> message) => message.Write(Logger, null);

    /// <summary>
    /// Logs <paramref name="message"/> with <paramref name="args"/> at <see cref="LogLevel.Debug"/>.
    /// </summary>
    public void Debug(string message, params object?[] args) => Logger.Log(LogLevel.Debug, message, args);

    /// <summary>
    /// Logs <paramref name="message"/> at <see cref="LogLevel.Information"/>.
    /// </summary>
    [Experimental(experimental, UrlFormat = experimentalUrl)]
    public void Info([InterpolatedStringHandlerArgument("")] ref Message<InfoLevel> message) => message.Write(Logger, null);

    /// <summary>
    /// Logs <paramref name="message"/> with <paramref name="args"/> at <see cref="LogLevel.Information"/>.
    /// </summary>
    public void Info(string message, params object?[] args) => Logger.Log(LogLevel.Information, message, args);

    /// <summary>
    /// Logs <paramref name="message"/> at <see cref="LogLevel.Warning"/>.
    /// </summary>
    [Experimental(experimental, UrlFormat = experimentalUrl)]
    public void Warn([InterpolatedStringHandlerArgument("")] ref Message<WarnLevel> message) => message.Write(Logger, null);

    /// <summary>
    /// Logs <paramref name="message"/> with <paramref name="args"/> at <see cref="LogLevel.Warning"/>.
    /// </summary>
    public void Warn(string message, params object?[] args) => Logger.Log(LogLevel.Warning, message, args);

    /// <summary>
    /// Logs <paramref name="message"/> and <paramref name="exception"/> at <see cref="LogLevel.Warning"/>.
    /// </summary>
    [Experimental(experimental, UrlFormat = experimentalUrl)]
    public void Warn(Exception? exception, [InterpolatedStringHandlerArgument("")] ref Message<WarnLevel> message) => message.Write(Logger, exception);

    /// <summary>
    /// Logs <paramref name="message"/> with <paramref name="args"/> and <paramref name="exception"/> at <see cref="LogLevel.Warning"/>.
    /// </summary>
    public void Warn(Exception? exception, string message, params object?[] args) => Logger.Log(LogLevel.Warning, exception, message, args);

    /// <summary>
    /// Logs <paramref name="message"/> at <see cref="LogLevel.Error"/>.
    /// </summary>
    [Experimental(experimental, UrlFormat = experimentalUrl)]
    public void Error([InterpolatedStringHandlerArgument("")] ref Message<ErrorLevel> message) => message.Write(Logger, null);

    /// <summary>
    /// Logs <paramref name="message"/> with <paramref name="args"/> at <see cref="LogLevel.Error"/>.
    /// </summary>
    public void Error(string message, params object?[] args) => Logger.Log(LogLevel.Error, message, args);

    /// <summary>
    /// Logs <paramref name="message"/> and <paramref name="exception"/> at <see cref="LogLevel.Error"/>.
    /// </summary>
    [Experimental(experimental, UrlFormat = experimentalUrl)]
    public void Error(Exception? exception, [InterpolatedStringHandlerArgument("")] ref Message<ErrorLevel> message) => message.Write(Logger, exception);

    /// <summary>
    /// Logs <paramref name="message"/> with <paramref name="args"/> and <paramref name="exception"/> at <see cref="LogLevel.Error"/>.
    /// </summary>
    public void Error(Exception? exception, string message, params object?[] args) => Logger.Log(LogLevel.Error, exception, message, args);

    /// <summary>
    /// Logs <paramref name="message"/> at <see cref="LogLevel.Critical"/>.
    /// </summary>
    [Experimental(experimental, UrlFormat = experimentalUrl)]
    public void Fatal([InterpolatedStringHandlerArgument("")] ref Message<FatalLevel> message) => message.Write(Logger, null);

    /// <summary>
    /// Logs <paramref name="message"/> with <paramref name="args"/> at <see cref="LogLevel.Critical"/>.
    /// </summary>
    public void Fatal(string message, params object?[] args) => Logger.Log(LogLevel.Critical, message, args);

    /// <summary>
    /// Logs <paramref name="message"/> and <paramref name="exception"/> at <see cref="LogLevel.Critical"/>.
    /// </summary>
    [Experimental(experimental, UrlFormat = experimentalUrl)]
    public void Fatal(Exception? exception, [InterpolatedStringHandlerArgument("")] ref Message<FatalLevel> message) => message.Write(Logger, exception);

    /// <summary>
    /// Logs <paramref name="message"/> with <paramref name="args"/> and <paramref name="exception"/> at <see cref="LogLevel.Critical"/>.
    /// </summary>
    public void Fatal(Exception? exception, string message, params object?[] args) => Logger.Log(LogLevel.Critical, exception, message, args);

    /// <summary>
    /// The logger of <paramref name="category"/>, one per category, writing to the factory given to
    /// <see cref="Use"/>; until then, and after it ends, logs go nowhere.
    /// </summary>
    /// <param name="category">The logger's category.</param>
    protected static ILogger CreateLogger(string category)
    {
        return loggers.GetOrAdd(category, static category => new CurrentLogger(category));
    }

    /// <summary>
    /// Writes every <see cref="LogSource"/>'s logs to <paramref name="loggerFactory"/> until the returned
    /// <see cref="IDisposable"/> is disposed, which goes back to logging nowhere unless another factory is
    /// in use by then, and drops every logger created from <paramref name="loggerFactory"/>.
    /// </summary>
    public static IDisposable Use(ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(loggerFactory);
        Volatile.Write(ref factory, loggerFactory);

        return new Release(loggerFactory);
    }

    /// <summary>
    /// A log level of <see cref="Message{TLevel}"/>.
    /// </summary>
    public interface ILevel
    {
        /// <summary>
        /// The level logged at.
        /// </summary>
        static abstract LogLevel Level { get; }
    }

    /// <summary>
    /// <see cref="LogLevel.Trace"/>.
    /// </summary>
    public readonly struct TraceLevel : ILevel
    {
        /// <inheritdoc/>
        public static LogLevel Level => LogLevel.Trace;
    }

    /// <summary>
    /// <see cref="LogLevel.Debug"/>.
    /// </summary>
    public readonly struct DebugLevel : ILevel
    {
        /// <inheritdoc/>
        public static LogLevel Level => LogLevel.Debug;
    }

    /// <summary>
    /// <see cref="LogLevel.Information"/>.
    /// </summary>
    public readonly struct InfoLevel : ILevel
    {
        /// <inheritdoc/>
        public static LogLevel Level => LogLevel.Information;
    }

    /// <summary>
    /// <see cref="LogLevel.Warning"/>.
    /// </summary>
    public readonly struct WarnLevel : ILevel
    {
        /// <inheritdoc/>
        public static LogLevel Level => LogLevel.Warning;
    }

    /// <summary>
    /// <see cref="LogLevel.Error"/>.
    /// </summary>
    public readonly struct ErrorLevel : ILevel
    {
        /// <inheritdoc/>
        public static LogLevel Level => LogLevel.Error;
    }

    /// <summary>
    /// <see cref="LogLevel.Critical"/>.
    /// </summary>
    public readonly struct FatalLevel : ILevel
    {
        /// <inheritdoc/>
        public static LogLevel Level => LogLevel.Critical;
    }

    /// <summary>
    /// Builds a log line from an interpolated string, when <typeparamref name="TLevel"/> is enabled on the
    /// source's logger: the message (values formatted with the invariant culture, a date or time without a format
    /// with <c>"O"</c>), its template, and each value by name.
    /// </summary>
    /// <typeparam name="TLevel">The level logged at.</typeparam>
    [InterpolatedStringHandler]
    public ref struct Message<TLevel> where TLevel : ILevel
    {
        private readonly KeyValuePair<string, object?>[]? values;
        private DefaultInterpolatedStringHandler text;
        private DefaultInterpolatedStringHandler template;
        private int count;

        /// <summary>
        /// Starts a log line on <paramref name="source"/>'s logger.
        /// </summary>
        public Message(int literalLength, int formattedCount, LogSource source, out bool isEnabled)
        {
            isEnabled = source.Logger.IsEnabled(TLevel.Level);
            if (!isEnabled)
            {
                return;
            }

            values = new KeyValuePair<string, object?>[formattedCount + 1];
            text = new(literalLength, formattedCount, CultureInfo.InvariantCulture);
            template = new(literalLength, formattedCount);
        }

        /// <summary>
        /// Appends <paramref name="value"/> to the message and, braces escaped, to the template.
        /// </summary>
        public void AppendLiteral(string value)
        {
            text.AppendLiteral(value);
            template.AppendLiteral(value.Replace("{", "{{").Replace("}", "}}"));
        }

        /// <summary>
        /// Appends <paramref name="value"/> to the message, and the placeholder <c>{name}</c> or
        /// <c>{name:format}</c> to the template.
        /// </summary>
        public void AppendFormatted<T>(T value, string? format = null, [CallerArgumentExpression(nameof(value))] string name = "")
        {
            name = Name(name);
            text.AppendFormatted(value, format ?? (value is DateTime or DateTimeOffset or DateOnly or TimeOnly ? "O" : null));
            template.AppendLiteral("{");
            template.AppendLiteral(name);
            if (format is not null)
            {
                template.AppendLiteral(":");
                template.AppendLiteral(format);
            }
            template.AppendLiteral("}");
            values![count++] = new(name, value);
        }

        [SuppressMessage("Performance", "CA1873", Justification = "Reached only when the level is enabled.")]
        internal void Write(ILogger logger, Exception? exception)
        {
            if (values is null)
            {
                return;
            }

            values[count] = new(originalFormat, template.ToStringAndClear());
            logger.Log(TLevel.Level, default, new State(values, text.ToStringAndClear()), exception, static (state, _) => state.Text);
        }
    }

    private static string Name(string expression)
    {
        foreach (var c in expression)
        {
            if (!IsNameChar(c))
            {
                return string.Create(expression.Length, expression, static (name, expression) =>
                {
                    for (var i = 0; i < name.Length; i++)
                    {
                        name[i] = IsNameChar(expression[i]) ? expression[i] : '_';
                    }
                });
            }
        }

        return expression;
    }

    private static bool IsNameChar(char c) => char.IsLetterOrDigit(c) || c is '_' or '.';

    private sealed class State(KeyValuePair<string, object?>[] values, string text) : IReadOnlyList<KeyValuePair<string, object?>>
    {
        public string Text => text;

        public int Count => values.Length;

        public KeyValuePair<string, object?> this[int index] => values[index];

        public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => ((IEnumerable<KeyValuePair<string, object?>>)values).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString() => text;
    }

    private sealed class Release(ILoggerFactory loggerFactory) : IDisposable
    {
        private ILoggerFactory? inUse = loggerFactory;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref inUse, null) is not { } loggerFactory)
            {
                return;
            }

            Interlocked.CompareExchange(ref factory, NullLoggerFactory.Instance, loggerFactory);

            foreach (var logger in loggers.Values)
            {
                logger.Forget(loggerFactory);
            }
        }
    }

    /// <summary>
    /// Forwards to the logger of <c>category</c> from the factory in use, recreating it when that changes.
    /// </summary>
    private sealed class CurrentLogger(string category) : ILogger
    {
        private static readonly Created none = new(NullLoggerFactory.Instance, NullLogger.Instance);

        private Created created = none;

        private ILogger Logger
        {
            get
            {
                var current = Volatile.Read(ref factory);
                var last = created;
                if (last.Factory == current)
                {
                    return last.Logger;
                }

                var next = new Created(current, current.CreateLogger(category));
                created = next;

                return next.Logger;
            }
        }

        public void Forget(ILoggerFactory loggerFactory)
        {
            var last = created;
            if (last.Factory == loggerFactory)
            {
                Interlocked.CompareExchange(ref created, none, last);
            }
        }

        public bool IsEnabled(LogLevel logLevel) => Logger.IsEnabled(logLevel);

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => Logger.BeginScope(state);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Logger.Log(logLevel, eventId, state, exception, formatter);
        }

        private sealed record Created(ILoggerFactory Factory, ILogger Logger);
    }
}
