using System.Diagnostics.Metrics;

namespace NewBitLabs.Diagnostics.Test;

/// <summary>
/// <see cref="MetricSource"/>: the meter a derived type's instruments record to.
/// </summary>
public sealed class MetricSourceTests
{
    [Test]
    public async Task Meter_has_the_given_name_and_version()
    {
        var instrument = Metered.Metric.SentInstrument;

        await Assert.That(instrument.Meter.Name).IsEqualTo("NewBitLabs.Diagnostics.Test.Metered");
        await Assert.That(instrument.Meter.Version).IsEqualTo("1.0");
    }

    [Test]
    public async Task Instruments_record_to_the_meter()
    {
        var sent = Metered.Metric.SentInstrument;
        var recorded = new List<(long Value, object? Provider)>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (instrument == sent)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            },
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) => recorded.Add((value, tags[0].Value)));
        listener.Start();

        Metered.Metric.Sent("smtp");

        await Assert.That(recorded).IsEquivalentTo([(1L, (object?)"smtp")]);
    }
}
