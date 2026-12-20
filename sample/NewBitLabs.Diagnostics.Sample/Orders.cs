using System.Diagnostics;
using NewBitLabs.Primitives;

namespace NewBitLabs.Diagnostics.Sample;

/// <summary>
/// Processes made-up orders, every <c>failEvery</c>th one out of stock.
/// </summary>
internal static class Orders
{
    private static readonly string[] countries = ["GR", "DE", "NL", "FR"];

    public static async Task ProcessAsync(int count, int failEvery, CancellationToken cancellationToken)
    {
        // "Orders.ProcessAsync": the type's name and the caller's
        using var batch = OrderTelemetry.SpanWithPrefix(nameof(Orders));
        batch.WithTag("orders.count", count).WithTag("orders.fail_every", failEvery);
        OrderTelemetry.Log.Info($"Processing {count} orders");

        var shipped = 0;
        for (var orderId = 1; orderId <= count; orderId++)
        {
            if (await ProcessOrderAsync(orderId, orderId % failEvery == 0, cancellationToken))
            {
                shipped++;
            }
        }

        batch.WithTag("orders.shipped", shipped).WithStatusOk();
        OrderTelemetry.Log.Info($"Shipped {shipped} of {count} orders");
    }

    private static async Task<bool> ProcessOrderAsync(int orderId, bool outOfStock, CancellationToken cancellationToken)
    {
        // "Orders.ProcessOrderAsync", a child of the batch span
        using var span = OrderTelemetry.SpanWithPrefix(nameof(Orders));
        var country = countries[orderId % countries.Length];
        var amount = Math.Round(10m + orderId * 7.35m, 2);
        span.WithTag("order.id", orderId).WithTag("order.country", country).WithTagJson("order.lines", [new OrderLine($"SKU-{orderId}", orderId)], SampleJson.Default.OrderLineArray);

        // Debug: shown for this category through appsettings.json; the holes are not evaluated when disabled
        OrderTelemetry.Log.Debug($"Order {orderId} totals {amount:F2} EUR");

        await Task.Delay(Random.Shared.Next(10, 40), cancellationToken);

        if (outOfStock)
        {
            var problem = Problem.New("OutOfStock", 409, "An item is out of stock.", $"SKU-{orderId} is out of stock.");

            // An "exception" event and an error status on the span, and one count in newbitlabs.problems
            span.WithProblem(problem, setError: true);
            OrderTelemetry.Metric.Failed();
            OrderTelemetry.Log.Warn($"Order {orderId} failed: {problem.Detail}");

            return false;
        }

        span.WithStatusOk();
        OrderTelemetry.Metric.Shipped(amount);
        OrderTelemetry.Log.Shipped(orderId, country);
        Shipping.Enqueue(orderId, country);

        return true;
    }
}
