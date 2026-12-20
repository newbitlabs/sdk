using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace NewBitLabs.Diagnostics.Test;

/// <summary>
/// A log line as a logger received it.
/// </summary>
internal sealed record LogEntry(string Category, LogLevel Level, string Message, IReadOnlyList<KeyValuePair<string, object?>> Values, Exception? Exception)
{
    public object? this[string name] => Values.Single(value => value.Key == name).Value;
}

/// <summary>
/// A logger factory keeping every log line at <c>minimum</c> or above.
/// </summary>
internal sealed class LogCapture : ILoggerProvider
{
    public LogCapture(LogLevel minimum = LogLevel.Trace)
    {
        Factory = LoggerFactory.Create(logging => logging.AddProvider(this).SetMinimumLevel(minimum));
    }

    public ILoggerFactory Factory { get; }

    public ConcurrentQueue<LogEntry> Entries { get; } = new();

    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

    public void Dispose()
    {
    }

    private sealed class Logger(LogCapture capture, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var values = state as IReadOnlyList<KeyValuePair<string, object?>> ?? [];
            capture.Entries.Enqueue(new(category, logLevel, formatter(state, exception), [.. values], exception));
        }
    }
}

/// <summary>
/// The log source of the tests.
/// </summary>
internal sealed partial class TestLogs() : LogSource(Category)
{
    public const string Category = "NewBitLabs.Diagnostics.Test";

    private readonly ILogger logger = CreateLogger(Category);

    public static TestLogs Log { get; } = new();

    public static ILogger Logger(string category) => CreateLogger(category);

    [LoggerMessage(LogLevel.Information, "Generated {Attempt}")]
    public partial void Generated(int attempt);
}

internal sealed class Logging(IServiceCollection services) : ILoggingBuilder
{
    public IServiceCollection Services => services;
}

internal sealed class StartLogger : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        TestLogs.Log.Info($"Started");

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class Traced : ITraceSource
{
    public static ActivitySource Trace { get; } = new("NewBitLabs.Diagnostics.Test.Traced");
}

internal sealed class Metered : IMetricSource<MeteredMetrics>
{
    public static MeteredMetrics Metric { get; } = new();
}

internal sealed class MeteredMetrics : MetricSource
{
    public MeteredMetrics() : base("NewBitLabs.Diagnostics.Test.Metered", "1.0")
    {
        SentInstrument = Meter.CreateCounter<long>("test.sent");
    }

    public Counter<long> SentInstrument { get; }

    public void Sent(string provider) => SentInstrument.Add(1, new KeyValuePair<string, object?>("provider", provider));
}

public sealed record TestOrder(int OrderId);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(TestOrder))]
public sealed partial class TraceJson : JsonSerializerContext;
