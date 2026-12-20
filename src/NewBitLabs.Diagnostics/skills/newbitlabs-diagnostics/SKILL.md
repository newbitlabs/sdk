---
name: newbitlabs-diagnostics
description: Rules for code using NewBitLabs.Diagnostics - naming spans with SpanWithPrefix(nameof(Type)), their kind, parents and links, tags and status with the With… members; metric instruments, units and tags on a MetricSource; log levels, templates and [LoggerMessage] methods on a LogSource, and connecting it to a host. Use when writing or reviewing code that traces, records metrics or logs through an ITraceSource, IMetricSource or ILogSource.
---

[naming]|OpenTelemetry's conventions; the rules below add only what they leave open
|span names:https://opentelemetry.io/docs/specs/otel/trace/api/#span
|tag keys, metric names:https://opentelemetry.io/docs/specs/semconv/general/naming/
|metric units, instruments:https://opentelemetry.io/docs/specs/semconv/general/metrics/
|existing keys:https://opentelemetry.io/docs/specs/semconv/registry/attributes/ (use one where it exists: `server.address`, `http.response.status_code`)
|logs:https://github.com/open-telemetry/opentelemetry-dotnet/blob/main/docs/logs/README.md

[span-name]
|default:`SpanWithPrefix(nameof(EmailSender))` in `EmailSender.SendAsync` starts `EmailSender.SendAsync`; the method name is the caller's, not passed
|generic:the prefix has no type arguments: `nameof(Repository<>)`, `nameof(Cache<,>)`
|step:a step needing its own span is a method of its own, named after the step: `SpanWithPrefix(nameof(Shipping))` in `DeliverAsync`, not `SpanWithPrefix(nameof(Shipping), "Deliver")`
|whole name:`Span(name)` for a span that is not one method: a callback `Span("Webhook.Received")`, a name known at run time `Span(typeof(TRequest).Name)`
|variant:`SpanWithSuffix("retry")` in `SendAsync` starts `SendAsync.retry`
|never:ids, amounts or user input in a name; those are tags

[span-kind]|pass `kind:` by name
|Internal:the default; work within the process
|Server:handling a request from another process
|Client:a call to another process: HTTP, SMTP, a database
|Producer:sending a message to be processed later
|Consumer:processing such a message, or a job run from a queue or a schedule

[span-parent]
|default:the current span, unless `parent:` is given
|queue:work queued for later stores `Activity.Current?.Id` (its W3C `traceparent`) and `Activity.Current?.TraceStateString`
|dequeue:`ActivityContext.TryParse(traceParent, traceState, isRemote: true, out var parent)`, then `SpanWithPrefix(nameof(Type), kind: ActivityKind.Consumer, parent: parent)`; a missing or invalid `traceparent` leaves `default`, the current span, with no check needed
|batch:one operation over items from many traces is a trace of its own, `span.WithLink(parent)` per item; `WithLink(default)` adds nothing

[span-use]
|end:`using var span = …;` ends it on dispose
|null:when nothing listens or the sampler drops it; the `With…` members do nothing on `null` and return the span: chain them without `?.`

[tags]
|values:`WithTag(key, value)` takes a `string`, `bool` or number as is, not formatted first; `ToString()` only for a value that is not `IFormattable`
|format:only when the default is not wanted: `WithTag("order.total", total, "F2")`; a date needs none (ISO 8601)
|collections:one tag with an array: `WithTags("order.skus", [.. skus])`, not a joined string
|objects:JSON through a source-generated `JsonTypeInfo`: `WithTagJson("order.lines", lines, AppJson.Default.OrderLineArray)`; the `JsonSerializerOptions` overload only in code neither trimmed nor AOT
|when:where the value is known: inputs at the start, results before the end
|resource:a value the same on every span of a source, such as the app's name or version, goes on the OpenTelemetry resource

[status]
|ok:`WithStatusOk()` when the operation succeeds
|error:`WithStatusError(description)` when it fails; the description says what failed, not the exception's stack
|problem:a NewBitLabs.Primitives `Problem` goes through that package's skill, `WithProblem` or `AddToSpan`, which sets the error status

[metrics]
|instruments:created once, in the `MetricSource` constructor, with one method per event: `OrderMetrics.Shipped(amount)`; callers never touch an instrument
|name:starts with the meter's name in lowercase: `myapp.orders.processed` for `MyApp.Orders`
|unit:in the `unit` argument
|description:on every instrument
|Counter<long>:what only goes up
|UpDownCounter<long>:what goes up and down, such as items in a queue
|Histogram<double>:a distribution, such as a duration in seconds or an amount
|tags:few values: an outcome, a provider, a status; never an id, an amount or user input; the same keys on every measurement of an instrument
|tag count:up to 3 as `KeyValuePair`s; more in a `TagList`, with `TryAdd` for tags a caller may have set
|register:the meter with `AddMeter`, the source with `AddSource`; a wildcard such as `MyApp.*` covers both

[logs]
|category:one per `LogSource`, the type's source name
|Trace:step-by-step detail, off outside development
|Debug:diagnostics for a developer
|Info:the normal flow, such as an operation finished
|Warn:something unexpected that was handled, such as a retry
|Error:an operation failed
|Fatal:the app can't continue
|template:constant, with named placeholders and arguments in order: `Log.Info("Shipped {OrderId} to {Country}", orderId, country)`; a value is never concatenated or interpolated into it
|arguments:evaluated before the level check; an expensive one at a level often off goes in a `[LoggerMessage]` method
|interpolated:experimental (`NBLDIAG001`): only where the project suppresses the ID
|hot path:a `[LoggerMessage]` method of the `LogSource`, on a field holding `CreateLogger(category)`
|exception:the first argument of `Warn`, `Error` or `Fatal`; its message is not repeated in the template
|never:secrets or personal data
|host:`builder.AddLogSources()`, after anything that registers its own `ILoggerFactory`; without a container `using var logs = LogSource.Use(loggerFactory);`
