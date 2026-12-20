using System.Text.Json;
using System.Text.Json.Serialization;

namespace NewBitLabs.Diagnostics.Sample;

/// <summary>
/// An order line, tagged on the order's span as JSON.
/// </summary>
internal sealed record OrderLine(string Sku, int Quantity);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(OrderLine[]))]
internal sealed partial class SampleJson : JsonSerializerContext;
