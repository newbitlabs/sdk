using System.Diagnostics.Metrics;

namespace NewBitLabs.Diagnostics;

/// <summary>
/// Owns a <see cref="System.Diagnostics.Metrics.Meter"/>. A derived type creates its instruments
/// from <see cref="Meter"/> and exposes methods recording to them.
/// </summary>
public abstract class MetricSource
{
    /// <param name="name">The meter's name.</param>
    /// <param name="version">The meter's version.</param>
    protected MetricSource(string name, string? version = null)
    {
        Meter = new(name, version);
    }

    /// <summary>
    /// The meter the derived type's instruments are created from.
    /// </summary>
    protected Meter Meter { get; }
}
