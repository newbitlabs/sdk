using System.Collections.Immutable;

namespace NewBitLabs.Primitives.Sample;

/// <summary>
/// An order of <see cref="Quantity"/> units of <see cref="Product"/>.
/// </summary>
public sealed record Order(string Id, string Product, int Quantity);

/// <summary>
/// An in-memory order store whose operations return <see cref="Result{T}"/>.
/// </summary>
public sealed class Orders
{
    private readonly Dictionary<string, Order> orders = new()
    {
        ["A-1"] = new("A-1", "Widget", 3),
    };

    private int stock = 5;

    /// <summary>
    /// The order, or <c>Problem.NotFound</c>.
    /// </summary>
    public Result<Order> Find(string id)
    {
        return orders.TryGetValue(id, out var order) ? order : Problem.NotFound with { Detail = $"No order '{id}'." };
    }

    /// <summary>
    /// The stored order, or <c>Problem.Invalid</c> with its validation failures.
    /// </summary>
    public Result<Order> Place(Order order)
    {
        var failures = Validate(order);
        if (!failures.IsEmpty)
        {
            return Problem.Invalid.WithValidationFailures(failures);
        }

        orders[order.Id] = order;
        return order;
    }

    /// <summary>
    /// The order's price; throws for an unknown product.
    /// </summary>
    public Task<decimal> PriceAsync(Order order, CancellationToken ct) => order.Product switch
    {
        "Widget" => Task.FromResult(order.Quantity * 2.5m),
        _ => throw new KeyNotFoundException($"No price for '{order.Product}'."),
    };

    /// <summary>
    /// Reserves the order's units: the units left in stock, or <c>Problem.Conflict</c> when too few are left.
    /// </summary>
    public async Task<Result<int>> ReserveAsync(Order order, CancellationToken ct)
    {
        await Task.Yield();

        if (order.Quantity > stock)
        {
            return Problem.Conflict with { Detail = $"Only {stock} left." };
        }

        stock -= order.Quantity;
        return stock;
    }

    private static ImmutableArray<Failure> Validate(Order order)
    {
        var failures = ImmutableArray.CreateBuilder<Failure>();

        if (string.IsNullOrWhiteSpace(order.Id)) failures.Add(new(nameof(Order.Id), "Id is required."));
        if (order.Quantity <= 0) failures.Add(new(nameof(Order.Quantity), "Quantity must be positive."));

        return failures.ToImmutable();
    }
}
