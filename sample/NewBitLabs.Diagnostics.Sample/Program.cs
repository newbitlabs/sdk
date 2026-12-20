using NewBitLabs.Diagnostics.Sample;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = Host.CreateApplicationBuilder(args);

// LogSource writes to the host's logging (console, levels from appsettings.json) until the host is disposed
builder.AddLogSources();

var telemetry = builder.Configuration.GetSection("Telemetry");
var otel = builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("NewBitLabs.Diagnostics.Sample"))
    .WithTracing(tracing =>
    {
        foreach (var source in telemetry.GetSection("Sources").Get<string[]>() ?? [])
        {
            tracing.AddSource(source);
        }
        if (telemetry.GetValue<bool>("Console"))
        {
            tracing.AddConsoleExporter();
        }
    })
    .WithMetrics(metrics =>
    {
        foreach (var meter in telemetry.GetSection("Meters").Get<string[]>() ?? [])
        {
            metrics.AddMeter(meter);
        }
        if (telemetry.GetValue<bool>("Console"))
        {
            metrics.AddConsoleExporter();
        }
    })
    .WithLogging();

if (telemetry["OtlpEndpoint"] is { Length: > 0 } endpoint)
{
    otel.UseOtlpExporter(OtlpExportProtocol.Grpc, new Uri(endpoint));
}

using var host = builder.Build();
await host.StartAsync();

var orders = builder.Configuration.GetSection("Orders");
await Orders.ProcessAsync(orders.GetValue("Count", 6), orders.GetValue("FailEvery", 3), CancellationToken.None);
await Shipping.DispatchAsync(CancellationToken.None);

await host.StopAsync();
