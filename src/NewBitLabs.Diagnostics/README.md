# NewBitLabs.Diagnostics

[![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Diagnostics)](https://www.nuget.org/packages/NewBitLabs.Diagnostics)

NewBitLabs.Diagnostics is a library for tracing, metrics and logging. It contains trace, metric and log sources for a
type, reached through its static members: a type implements one interface per signal and gets span, tag and log
helpers. The package records nothing itself.

```csharp
internal sealed class EmailTelemetry : ITraceSource, IMetricSource<EmailMetrics>, ILogSource<EmailLogs>
{
    public static ActivitySource Trace { get; } = new("MyApp.Email");
    public static EmailMetrics Metric { get; } = new("MyApp.Email");
    public static EmailLogs Log { get; } = new();
}

using var span = EmailTelemetry.Span();
EmailTelemetry.Metric.Sent(provider);
EmailTelemetry.Log.Info("Sent {EmailId} through {Provider}", emailId, provider);
```

## Traces

`ITraceSource` has a static `Trace`, the type's `ActivitySource`. Its extensions start spans:

| Member | Span name |
|---|---|
| `Span(name, kind, parent)` | `name`, the caller's member name by default |
| `SpanWithPrefix(prefix, name, …)` | `{prefix}.{name}` |
| `SpanWithSuffix(suffix, name, …)` | `{name}.{suffix}` |
| `CurrentSpan` | `Activity.Current` |

`SpanWithPrefix(nameof(EmailSender))`, called in `EmailSender.SendAsync`, starts `EmailSender.SendAsync`.

The span's parent is `parent`, or the current span when `parent` is `default`. A parent stored as a W3C
`traceparent`, such as with a queued job, is read with `ActivityContext.TryParse`:

```csharp
ActivityContext.TryParse(job.TraceParent, job.TraceState, isRemote: true, out var parent);
using var span = EmailTelemetry.SpanWithPrefix(nameof(EmailJob), kind: ActivityKind.Consumer, parent: parent);
```

`Activity?` extensions, in `System.Diagnostics`, chain, return the activity, and do nothing on `null`, so a span that
wasn't created needs no `?.`:

| Member | Adds or sets |
|---|---|
| `WithTag(key, value, format)` | `key`, `format` optional for an `IFormattable` |
| `WithTags(key, values, format)` | `key`, with an array of `values`: `[.. list]` for a list |
| `WithTagJson(key, value, jsonTypeInfo)` | `key`, the value as JSON through its `JsonTypeInfo` |
| `WithTagJson(key, value, jsonOptions)` | as above, through reflection (`JsonSerializerOptions.Web` by default): a trim and AOT warning |
| `WithLink(context)` | a link to the span `context`, such as one from another trace; none for `default` |
| `WithStatusOk()`, `WithStatusError(description)`, `WithStatus(status, description)` | the status |

`WithTag` keeps a `string`, `bool`, `long` or `double` as is; smaller numbers widen to `long` or `double`. It formats
a `char`, a `ulong` and any other `IFormattable` (dates, `decimal`, `Guid`, enums) with the invariant culture and the
given format; a date or time without one gets `"O"`, ISO 8601: `2026-12-19T10:30:15.1230000+02:00`. Any other value
doesn't compile: format it, or use `WithTagJson`. `WithTags` does the same for arrays: numbers stay numbers, widened, a
`byte` array stays a `byte` array, and any other `IFormattable` becomes strings.

```csharp
using var span = EmailTelemetry.Span();
span.WithTag("email.attempt", attempt).WithTag("email.provider", provider).WithTag("email.sent_at", sentAt).WithStatusOk();
span.WithTags("email.recipients", [.. recipients]);
```

`TagList` extensions, also in `System.Diagnostics`: `TryAdd`, `TryAddRange`, adding tags whose keys are not present.

## Metrics

`IMetricSource<TMetricSource>` has a static `Metric`, the type's `TMetricSource`. A `MetricSource` owns a
`Meter` created from a name and version; a derived type creates its instruments and exposes methods
recording to them:

```csharp
internal sealed class EmailMetrics : MetricSource
{
    private readonly Counter<long> sent;

    public EmailMetrics(string name) : base(name)
    {
        sent = Meter.CreateCounter<long>("myapp.email.sent");
    }

    public void Sent(string provider) => sent.Add(1, new KeyValuePair<string, object?>("provider", provider));
}
```

## Logs

`ILogSource<TLogSource>` has a static `Log`, the type's `TLogSource`. A `LogSource` logs to one category:

| Method | Level |
|---|---|
| `Trace`, `Debug`, `Info` | `Trace`, `Debug`, `Information` |
| `Warn`, `Error`, `Fatal`, also with an exception first | `Warning`, `Error`, `Critical` |

Each takes an interpolated string or a template with arguments:

- Interpolated: formatted only when the level is enabled. Each hole becomes a placeholder named after its
  expression: `$"Sent {emailId}"` logs the template `Sent {emailId}` with the value of `emailId`; values
  are formatted with the invariant culture, a date or time without a format with `"O"`. A character other than
  a letter, digit, `_` or `.` becomes `_` in the name: `{Math.Max(a, b)}` is named `Math.Max_a__b_`; give a complex
  value a local first. Alignment (`{x,5}`) is not supported.
- Template: `"Sent {EmailId}", emailId`, the `LoggerExtensions` form; arguments are evaluated before the
  level is checked.

### NBLDIAG001

The interpolated overloads are `[Experimental("NBLDIAG001")]`: a call is an error until the project suppresses the ID.

```xml
<NoWarn>$(NoWarn);NBLDIAG001</NoWarn>
```

With the level enabled, an interpolated call builds its template on every call and costs about twice a
`LoggerExtensions` call; with it disabled, about a quarter, allocating nothing. The template overloads are not
experimental.

A derived type may declare `[LoggerMessage]` methods against a field of its own:

```csharp
internal sealed partial class EmailLogs() : LogSource("MyApp.Email")
{
    private readonly ILogger logger = CreateLogger("MyApp.Email");

    [LoggerMessage(LogLevel.Warning, "Retry {Attempt} at {At}")]
    public partial void RetryScheduled(int attempt, DateTimeOffset at);
}
```

`CreateLogger` returns one logger per category. Loggers write to the factory given to `LogSource.Use`
until the returned `IDisposable` is disposed; before that, and after, logs go nowhere. Disposing drops
every logger created from that factory. One factory is in use per process: the last one given.

With a service container (any host, Blazor WebAssembly, …), `AddLogSources`, in `Microsoft.Extensions.Hosting` for a host
builder and `Microsoft.Extensions.Logging` for a logging builder, uses its `ILoggerFactory` from
when the container creates it (a host does on `Build`) until the container disposes it. It wraps the factory registered
last: call it after anything that registers a factory of its own.

```csharp
builder.AddLogSources();         // an IHostApplicationBuilder
builder.Logging.AddLogSources(); // any ILoggingBuilder
```

Without one:

```csharp
using var logs = LogSource.Use(loggerFactory);
```

## OpenTelemetry

Sources are found by name; register the names, or a wildcard, with the host's OpenTelemetry:

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource("MyApp.*"))
    .WithMetrics(metrics => metrics.AddMeter("MyApp.*"));
```

A log's category is exported as its instrumentation scope.

## Guidelines

The package ships the agent skill `skills/newbitlabs-diagnostics/SKILL.md`, with the rules for code using it. The
repository's samples, `NewBitLabs.Diagnostics.Sample` and its native AOT build `NewBitLabs.Diagnostics.Sample.Aot`, run
each feature.
