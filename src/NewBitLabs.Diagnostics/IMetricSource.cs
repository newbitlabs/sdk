namespace NewBitLabs.Diagnostics;

/// <summary>
/// A type that emits metrics, through the instruments of its <typeparamref name="TMetricSource"/>.
/// </summary>
/// <typeparam name="TMetricSource">The type holding the instruments and the methods recording to them.</typeparam>
public interface IMetricSource<TMetricSource> where TMetricSource : MetricSource
{
    /// <summary>
    /// The one <typeparamref name="TMetricSource"/> of the implementing type.
    /// </summary>
    static abstract TMetricSource Metric { get; }
}
