using System.Collections.Concurrent;
using System.Diagnostics;

namespace NewBitLabs.Diagnostics.Sample;

/// <summary>
/// A shipped order waiting for delivery, with the trace context of the span that queued it, as a queue or a
/// database row would store it.
/// </summary>
internal sealed record Shipment(int OrderId, string Country, string? TraceParent, string? TraceState);

/// <summary>
/// Queues shipped orders and delivers them later, in one dispatch.
/// </summary>
internal static class Shipping
{
    private static readonly ConcurrentQueue<Shipment> queue = new();

    public static void Enqueue(int orderId, string country)
    {
        // Activity.Id is the W3C traceparent of the current span, the order's
        queue.Enqueue(new Shipment(orderId, country, Activity.Current?.Id, Activity.Current?.TraceStateString));
    }

    public static async Task DispatchAsync(CancellationToken cancellationToken)
    {
        // "Shipping.DispatchAsync", a trace of its own linked to each order's span: one operation for many orders
        using var dispatch = OrderTelemetry.SpanWithPrefix(nameof(Shipping), kind: ActivityKind.Consumer);
        var delivered = 0;
        while (queue.TryDequeue(out var shipment))
        {
            // default when nothing was traced: no link, and the delivery's parent is the dispatch
            ActivityContext.TryParse(shipment.TraceParent, shipment.TraceState, isRemote: true, out var order);
            dispatch.WithLink(order);
            await DeliverAsync(shipment, order, cancellationToken);
            delivered++;
        }

        dispatch.WithTag("shipments.delivered", delivered).WithStatusOk();
    }

    private static async Task DeliverAsync(Shipment shipment, ActivityContext order, CancellationToken cancellationToken)
    {
        // "Shipping.DeliverAsync", continuing the order's trace
        using var delivery = OrderTelemetry.SpanWithPrefix(nameof(Shipping), kind: ActivityKind.Consumer, parent: order);
        delivery.WithTag("order.id", shipment.OrderId).WithTag("order.country", shipment.Country);
        await Task.Delay(Random.Shared.Next(5, 20), cancellationToken);
        delivery.WithStatusOk();
        OrderTelemetry.Log.Info($"Delivered order {shipment.OrderId} to {shipment.Country}");
    }
}
