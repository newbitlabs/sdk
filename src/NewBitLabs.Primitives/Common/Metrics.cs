using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace NewBitLabs.Primitives.Common;

/// <summary>
/// The package's metrics: <c>newbitlabs.problems</c> counts each <see cref="Problem"/> recorded as a span error, tagged with
/// <c>span.source</c> and <c>span.name</c> (when there is a span), <c>problem.type</c> and <c>problem.status</c>.
/// Recorded only while a listener, such as OpenTelemetry with <see cref="MeterName"/> added, is subscribed.
/// </summary>
public static class Metrics
{
    /// <summary>
    /// The name of the package's <see cref="Meter"/>.
    /// </summary>
    public const string MeterName = "NewBitLabs.Primitives";

    private static readonly Meter meter = new(MeterName);

    private static readonly Counter<long> problems = meter.CreateCounter<long>("newbitlabs.problems", "{problem}", "Problems recorded as span errors.");

    internal static void Record(Problem problem, Activity? activity)
    {
        problems.Add(
            1,
            new("span.source", activity?.Source.Name),
            new("span.name", activity?.DisplayName),
            new("problem.type", problem.Type),
            new("problem.status", problem.Status)
        );
    }
}
