using System.Diagnostics;
using System.Text.Json;
using NewBitLabs.Primitives;
using NewBitLabs.Primitives.Sample;

var orders = new Orders();

// A value, a Problem or an Exception converts to Result<T>; switch matches both cases exhaustively.
Section("Matching");
foreach (var id in new[] { "A-1", "Z-9" })
{
    var text = orders.Find(id) switch
    {
        Some<Order> some => $"{some.Value.Quantity} x {some.Value.Product}",
        Problem problem => $"{problem.Type}: {problem.Detail}",
    };
    Console.WriteLine($"{id} -> {text}");
}

// IsOk(out value, out problem) for an early return.
Section("Early return");
Console.WriteLine(Describe("A-1"));
Console.WriteLine(Describe("Z-9"));

string Describe(string id)
{
    if (!orders.Find(id).IsOk(out var order, out var problem))
    {
        return problem.Is(Problem.NotFound, Problem.Invalid) ? $"cannot describe {id}: {problem}" : "unknown problem";
    }

    return $"{order.Id} is {order.Quantity} x {order.Product}";
}

// Option<T> is a value or None; null converts to None, a Nullable<T> converts with ToOption, and ToResult turns None
// into a problem.
Section("Option");
var notes = new Dictionary<string, string> { ["A-1"] = "Leave at the door." };
var floors = new Dictionary<string, int> { ["A-1"] = 3 };
foreach (var id in new[] { "A-1", "Z-9" })
{
    Option<string> note = notes.GetValueOrDefault(id);
    Console.WriteLine(note switch
    {
        Some<string> some => $"{id} note: {some.Value}",
        None => $"{id} has no note",
    });
    Console.WriteLine($"  as a result: {note.ToResult(Problem.NotFound)}");

    int? floor = floors.TryGetValue(id, out var f) ? f : null;
    Console.WriteLine($"  floor: {floor.ToOption()}");
}

// Then maps a value or binds a result, Match collapses both cases; thrown exceptions become problems.
Section("Chaining");
Console.WriteLine(orders.Find("A-1")
    .Then(order => order.Quantity)
    .Then(quantity => quantity >= 10 ? quantity : (Result<int>)(Problem.Invalid with { Detail = "Bulk orders start at 10." }))
    .Match(quantity => $"bulk order of {quantity}", problem => $"not bulk: {problem.Detail}"));

Console.WriteLine(Result.From(() => int.Parse("twelve")).Match(n => $"parsed {n}", problem => $"From: {problem.Type}"));

var price = await orders.Find("A-1").Then(orders.PriceAsync);
Console.WriteLine($"price of A-1: {price}");

orders.Place(new("B-2", "Gadget", 1));
var noPrice = await orders.Find("B-2").Then(orders.PriceAsync);
Console.WriteLine($"price of B-2: {noPrice}");
Console.WriteLine($"  no price for its product: {noPrice.IsEr(out var priceProblem) && priceProblem.Is<KeyNotFoundException>()}");

// An async step returning a result is flattened: its problem comes back as the chain's.
Console.WriteLine($"reserve A-1: {await orders.Find("A-1").Then(orders.ReserveAsync)} left");
Console.WriteLine($"reserve A-1 again: {await orders.Find("A-1").Then(orders.ReserveAsync)}");

// Extensions carry app-defined members; Problems.cs adds ValidationFailures with an extension(Problem) block.
Section("Extensions");
var placed = orders.Place(new("", "Widget", 0));
if (placed.IsEr(out var invalid))
{
    Console.WriteLine(invalid);
    foreach (var failure in invalid.ValidationFailures)
    {
        Console.WriteLine($"  {failure.Property}: {failure.Message}");
    }
}

// {"ok": value} / {"er": problem}; extensions are top-level problem members.
Section("JSON");
foreach (var result in new[] { orders.Find("A-1"), orders.Find("Z-9"), placed })
{
    var json = JsonSerializer.Serialize(result, SampleJson.Default.ResultOrder);
    var back = JsonSerializer.Deserialize(json, SampleJson.Default.ResultOrder);
    Console.WriteLine($"{json}  round trip: {back == result}");
}

// A single value is the same: {"ok": 5}, {"ok": "A-1"}.
Result<int> left = 5;
var leftJson = JsonSerializer.Serialize(left, SampleJson.Default.ResultInt32);
Console.WriteLine($"{leftJson}  round trip: {JsonSerializer.Deserialize(leftJson, SampleJson.Default.ResultInt32) == left}");
Result<string> orderId = "A-1";
var orderIdJson = JsonSerializer.Serialize(orderId, SampleJson.Default.ResultString);
Console.WriteLine($"{orderIdJson}  round trip: {JsonSerializer.Deserialize(orderIdJson, SampleJson.Default.ResultString) == orderId}");

// A problem recorded on a span becomes an "exception" event; each extension is a problem.{key} tag. The span's status
// is an error from status 500 up, or with setError: true.
Section("Spans");
using var listener = new ActivityListener
{
    ShouldListenTo = source => source.Name == "Sample",
    Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
    ActivityStopped = activity =>
    {
        Console.WriteLine($"{activity.DisplayName}: {activity.Status} ({activity.StatusDescription})");
        foreach (var activityEvent in activity.Events)
        {
            Console.WriteLine($"  event {activityEvent.Name}");
            foreach (var (key, value) in activityEvent.Tags)
            {
                Console.WriteLine($"    {key} = {value}");
            }
        }
    },
};
ActivitySource.AddActivityListener(listener);
using var activitySource = new ActivitySource("Sample");

using (activitySource.StartActivity("place-order"))
{
    if (orders.Place(new("", "Widget", 0)).IsEr(out var problem))
    {
        problem.AddToSpan();
    }
}

using (activitySource.StartActivity("price-order"))
{
    if ((await Result.From(() => orders.PriceAsync(new("C-3", "Gadget", 1), default))).IsEr(out var problem))
    {
        problem.AddToSpan(setError: true);
    }
}

static void Section(string title) => Console.WriteLine($"{Environment.NewLine}== {title}");
