using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace NewBitLabs.Diagnostics.Sample;

/// <summary>
/// The order processing's trace, metric and log sources, all named <see cref="Name"/>.
/// </summary>
internal sealed class OrderTelemetry : ITraceSource, IMetricSource<OrderMetrics>, ILogSource<OrderLogs>
{
    public const string Name = "Sample.Orders";

    public static ActivitySource Trace { get; } = new(Name);

    public static OrderMetrics Metric { get; } = new(Name);

    public static OrderLogs Log { get; } = new();
}

/// <summary>
/// The order instruments.
/// </summary>
internal sealed class OrderMetrics : MetricSource
{
    private readonly Counter<long> processed;
    private readonly Histogram<double> amounts;

    public OrderMetrics(string name) : base(name)
    {
        processed = Meter.CreateCounter<long>("sample.orders.processed", "{order}", "Orders processed, by outcome.");
        amounts = Meter.CreateHistogram<double>("sample.orders.amount", "EUR", "Amounts of shipped orders.");
    }

    public void Shipped(decimal amount)
    {
        processed.Add(1, new KeyValuePair<string, object?>("outcome", "shipped"));
        amounts.Record((double)amount);
    }

    public void Failed() => processed.Add(1, new KeyValuePair<string, object?>("outcome", "failed"));
}

/// <summary>
/// The order logs: the interpolated level methods of <see cref="LogSource"/>, plus a source-generated one.
/// </summary>
internal sealed partial class OrderLogs() : LogSource(OrderTelemetry.Name)
{
    private readonly ILogger logger = CreateLogger(OrderTelemetry.Name);

    [LoggerMessage(LogLevel.Information, "Shipped order {OrderId} to {Country}")]
    public partial void Shipped(int orderId, string country);
}
