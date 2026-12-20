# NewBitLabs.Diagnostics.Sample

Processes made-up orders through one `OrderTelemetry` type with trace, metric and log sources. Every
`FailEvery`th order is out of stock: its span gets a problem and an error status, and `newbitlabs.problems`
counts it.

Each shipped order is queued with its span's `traceparent`. A later dispatch, a trace of its own, links to each
order's span (`WithLink`), and each delivery continues its order's trace (`parent`). `OrderLogs.Shipped` is a
source-generated `[LoggerMessage]` method beside the interpolated level methods.

`NewBitLabs.Diagnostics.Sample.Aot` compiles the same sources and `appsettings.json` with `PublishAot`, so trim and AOT warnings fail its build; publishing it natively needs the [native AOT prerequisites](https://aka.ms/nativeaot-prerequisites).

```shell
dotnet run --project sample/NewBitLabs.Diagnostics.Sample
dotnet publish sample/NewBitLabs.Diagnostics.Sample.Aot
```

## appsettings.json

| Key | Effect |
|---|---|
| `Logging:LogLevel:Sample.Orders` | The orders' log level; `Debug` shows each order's total |
| `Logging:Console` | The console log format |
| `Telemetry:Sources` | Activity sources traced; wildcards allowed |
| `Telemetry:Meters` | Meters recorded; `NewBitLabs.*` includes `newbitlabs.problems` |
| `Telemetry:Console` | Writes spans and metrics (at exit) to the console |
| `Telemetry:OtlpEndpoint` | Also exports spans, metrics and logs over OTLP gRPC, e.g. `http://localhost:4317` |
| `Orders:Count`, `Orders:FailEvery` | How many orders, and which fail |

Any key can be overridden on the command line: `dotnet run --project sample/NewBitLabs.Diagnostics.Sample -- --Orders:Count=10`.

With the Aspire dashboard as the OTLP endpoint:

```shell
docker run --rm -p 18888:18888 -p 4317:18889 mcr.microsoft.com/dotnet/aspire-dashboard
dotnet run --project sample/NewBitLabs.Diagnostics.Sample -- --Telemetry:OtlpEndpoint=http://localhost:4317 --Telemetry:Console=false
```

The dashboard is at http://localhost:18888, with the login token in the container's log.
