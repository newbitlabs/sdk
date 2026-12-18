using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NewBitLabs.Primitives.Sample;

// Result<T> and Problem have converters, so the generator does not reach T or Problem through Result<T>: list them too.
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Result<Order>))]
[JsonSerializable(typeof(Result<int>))]
[JsonSerializable(typeof(Result<string>))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Problem))]
[JsonSerializable(typeof(ImmutableArray<Failure>))]
internal sealed partial class SampleJson : JsonSerializerContext;
