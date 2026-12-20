using System.Diagnostics;

namespace NewBitLabs.Diagnostics.Test;

/// <summary>
/// <see cref="ITraceSourceExtensions"/>: span names, kinds and parents.
/// </summary>
public sealed class ITraceSourceExtensionsTests
{
    private static readonly ActivityListener listener = new()
    {
        ShouldListenTo = source => source == Traced.Trace,
        Sample = (ref _) => ActivitySamplingResult.AllData,
    };

    static ITraceSourceExtensionsTests()
    {
        ActivitySource.AddActivityListener(listener);
    }

    [Test]
    public async Task Span_is_named_after_the_caller()
    {
        using var span = Traced.Span();

        await Assert.That(span!.OperationName).IsEqualTo(nameof(Span_is_named_after_the_caller));
    }

    [Test]
    public async Task Span_with_prefix_prepends_it()
    {
        using var span = Traced.SpanWithPrefix("Email");

        await Assert.That(span!.OperationName).IsEqualTo($"Email.{nameof(Span_with_prefix_prepends_it)}");
    }

    [Test]
    public async Task Span_with_suffix_appends_it()
    {
        using var span = Traced.SpanWithSuffix("retry");

        await Assert.That(span!.OperationName).IsEqualTo($"{nameof(Span_with_suffix_appends_it)}.retry");
    }

    [Test]
    public async Task Span_has_the_given_kind()
    {
        using var span = Traced.Span(kind: ActivityKind.Consumer);

        await Assert.That(span!.Kind).IsEqualTo(ActivityKind.Consumer);
    }

    [Test]
    public async Task Span_continues_the_given_parent()
    {
        ActivityContext.TryParse("00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01", null, isRemote: true, out var parent);
        using var current = Traced.Span("current");

        using var span = Traced.Span(parent: parent);

        await Assert.That(span!.TraceId.ToString()).IsEqualTo("0af7651916cd43dd8448eb211c80319c");
        await Assert.That(span.ParentSpanId.ToString()).IsEqualTo("b7ad6b7169203331");
        await Assert.That(span.HasRemoteParent).IsTrue();
    }

    [Test]
    public async Task Span_without_a_parent_continues_the_current_span()
    {
        using var current = Traced.Span("current");

        using var span = Traced.Span();

        await Assert.That(span!.Parent).IsSameReferenceAs(current);
    }

    [Test]
    public async Task Span_with_prefix_or_suffix_has_the_given_kind_and_parent()
    {
        var parent = new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);

        using var prefixed = Traced.SpanWithPrefix("Email", kind: ActivityKind.Producer, parent: parent);
        using var suffixed = Traced.SpanWithSuffix("retry", kind: ActivityKind.Client, parent: parent);

        await Assert.That(prefixed!.Kind).IsEqualTo(ActivityKind.Producer);
        await Assert.That(prefixed.ParentSpanId).IsEqualTo(parent.SpanId);
        await Assert.That(suffixed!.Kind).IsEqualTo(ActivityKind.Client);
        await Assert.That(suffixed.ParentSpanId).IsEqualTo(parent.SpanId);
    }
}
