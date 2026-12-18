using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Text.Json;
using System.Text.Json.Serialization;
using NewBitLabs.Primitives.Common;

namespace NewBitLabs.Primitives.Test;

internal sealed record Order(string Id, int Quantity);

internal sealed record Customer(string Name, Option<string> Nickname);

// Result<T> and Problem have converters, so the generator needs T and Problem listed
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Result<Order>))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Result<None>))]
[JsonSerializable(typeof(None))]
[JsonSerializable(typeof(Result<Result<int>>))]
[JsonSerializable(typeof(Result<int>))]
[JsonSerializable(typeof(Result<string>))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(Problem))]
[JsonSerializable(typeof(Customer))]
[JsonSerializable(typeof(Option<int>))]
internal sealed partial class TestJson : JsonSerializerContext;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault)]
[JsonSerializable(typeof(Customer))]
internal sealed partial class IgnoreDefaultJson : JsonSerializerContext;

[JsonSerializable(typeof(Problem))]
[JsonSerializable(typeof(Result<string>))]
[JsonSerializable(typeof(string))]
internal sealed partial class CaseSensitiveJson : JsonSerializerContext;

/// <summary>
/// Tags of each <c>newbitlabs.problems</c> measurement of one problem type; other tests record concurrently.
/// </summary>
internal sealed class ProblemCounter : IDisposable
{
    private readonly MeterListener meterListener = new();

    public ConcurrentQueue<Dictionary<string, object?>> Measurements { get; } = new();

    public ProblemCounter(string problemType)
    {
        meterListener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == Metrics.MeterName && instrument.Name == "newbitlabs.problems")
            {
                l.EnableMeasurementEvents(instrument);
            }
        };
        meterListener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
        {
            var measurement = tags.ToArray().ToDictionary();
            if (value == 1 && measurement.GetValueOrDefault("problem.type") as string == problemType)
            {
                Measurements.Enqueue(measurement);
            }
        });
        meterListener.Start();
    }

    public void Dispose() => meterListener.Dispose();
}
