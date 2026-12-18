using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.Json;
using NewBitLabs.Primitives.Common;

namespace NewBitLabs.Primitives.Test;

/// <summary>
/// <see cref="ProblemActivityExtensions"/>, <see cref="Problem.AddToSpan(bool?, in TagList, DateTimeOffset)"/> and <see cref="Metrics"/>: a problem as a span's exception event, its error status and count.
/// </summary>
public sealed class ProblemSpanTests
{
    private static readonly ActivitySource source = new("NewBitLabs.Primitives.Test");

    private static readonly ActivityListener listener = new()
    {
        ShouldListenTo = static candidate => candidate == source,
        Sample = static (ref _) => ActivitySamplingResult.AllData,
    };

    static ProblemSpanTests()
    {
        ActivitySource.AddActivityListener(listener);
    }

    [Test]
    public async Task WithProblem_adds_an_exception_event()
    {
        using var activity = new Activity("test");
        var problem = new Problem
        {
            Type = "NotFound",
            Status = 404,
            Detail = "No order",
            Extensions = ImmutableDictionary<string, JsonElement>.Empty
                .Add("orderId", JsonSerializer.SerializeToElement("A-1"))
                .Add("count", JsonSerializer.SerializeToElement(2)),
        };

        var chained = activity.WithProblem(problem);

        var tags = EventTags(activity);
        await Assert.That(chained).IsSameReferenceAs(activity);
        await Assert.That(activity.Events.Single().Name).IsEqualTo("exception");
        await Assert.That(tags).IsEquivalentTo(new Dictionary<string, object?>
        {
            ["exception.message"] = "No order",
            ["exception.type"] = "NotFound",
            ["problem.status"] = 404,
            ["problem.orderId"] = "A-1",
            ["problem.count"] = "2",
        });
        await Assert.That(activity.Status).IsEqualTo(ActivityStatusCode.Unset);
    }

    [Test]
    public async Task WithProblem_adds_the_exception_and_its_message_when_it_differs()
    {
        using var activity = new Activity("test");
        var exception = new InvalidOperationException("broken");

        activity.WithProblem(Problem.New(exception)).WithProblem(Problem.New("Failed", detail: "Order failed", exception: exception));

        var same = activity.Events.First().Tags.ToDictionary();
        var differs = activity.Events.Last().Tags.ToDictionary();
        await Assert.That(same["exception.stacktrace"]).IsEqualTo(exception.ToString());
        await Assert.That(same["exception.inner.type"]).IsEqualTo("System.InvalidOperationException");
        await Assert.That(same.ContainsKey("exception.inner.message")).IsFalse();
        await Assert.That(differs["exception.inner.message"]).IsEqualTo("broken");
    }

    [Test]
    public async Task WithProblem_keeps_given_tags_and_timestamp()
    {
        using var activity = new Activity("test");
        var timestamp = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

        activity.WithProblem(Problem.New("NotFound"), tags: new TagList { { "exception.type", "custom" }, { "extra", 1 } }, timestamp: timestamp);

        var tags = EventTags(activity);
        await Assert.That(tags["exception.type"]).IsEqualTo("custom");
        await Assert.That(tags["extra"]).IsEqualTo(1);
        await Assert.That(activity.Events.Single().Timestamp).IsEqualTo(timestamp);
    }

    [Test]
    public async Task WithProblem_with_setError_sets_the_error_status_and_counts_the_problem()
    {
        var problem = Problem.New($"Counted.{Guid.NewGuid()}", 409);
        using var counter = new ProblemCounter(problem.Type);
        using var activity = source.StartActivity("counted")!;

        activity.WithProblem(problem, setError: true);

        await Assert.That(activity.Status).IsEqualTo(ActivityStatusCode.Error);
        await Assert.That(activity.StatusDescription).IsEqualTo(problem.ToString());
        await Assert.That(counter.Measurements.Single()).IsEquivalentTo(new Dictionary<string, object?>
        {
            ["span.source"] = source.Name,
            ["span.name"] = "counted",
            ["problem.type"] = problem.Type,
            ["problem.status"] = 409,
        });
    }

    [Test]
    public async Task WithProblem_on_null_records_nothing_but_counts_an_error()
    {
        var problem = Problem.New($"Counted.{Guid.NewGuid()}");
        using var counter = new ProblemCounter(problem.Type);
        Activity? activity = null;

        var chained = activity.WithProblem(problem, setError: false).WithProblem(problem, setError: true);

        await Assert.That(chained).IsNull();
        var measurement = counter.Measurements.Single();
        await Assert.That(measurement["span.source"]).IsNull();
        await Assert.That(measurement["span.name"]).IsNull();
    }

    [Test]
    [Arguments(null, null, false)]
    [Arguments(null, true, true)]
    [Arguments(500, null, true)]
    [Arguments(503, null, true)]
    [Arguments(404, null, false)]
    [Arguments(499, null, false)]
    [Arguments(500, false, false)]
    [Arguments(404, true, true)]
    public async Task WithProblem_is_an_error_when_set_or_by_default_for_500_and_up(int? status, bool? setError, bool isError)
    {
        var problem = Problem.New($"Counted.{Guid.NewGuid()}", status);
        using var counter = new ProblemCounter(problem.Type);
        using var activity = new Activity("test");

        activity.WithProblem(problem, setError);

        await Assert.That(activity.Status).IsEqualTo(isError ? ActivityStatusCode.Error : ActivityStatusCode.Unset);
        await Assert.That(counter.Measurements.Count).IsEqualTo(isError ? 1 : 0);
        await Assert.That(activity.Events.Count()).IsEqualTo(setError is false ? 0 : 1);
    }

    [Test]
    public async Task WithProblem_on_a_span_not_recording_adds_no_event_but_sets_and_counts_an_error()
    {
        var problem = Problem.New($"Counted.{Guid.NewGuid()}", 500);
        using var counter = new ProblemCounter(problem.Type);
        using var activity = new Activity("propagated") { IsAllDataRequested = false };

        activity.WithProblem(problem);

        await Assert.That(activity.Events).IsEmpty();
        await Assert.That(activity.Status).IsEqualTo(ActivityStatusCode.Error);
        await Assert.That(counter.Measurements.Count).IsEqualTo(1);
    }

    [Test]
    public async Task AddToSpan_records_on_the_current_span_and_returns_the_problem()
    {
        var problem = Problem.New("NotFound");
        using var current = new Activity("current").Start();

        var returned = problem.AddToSpan(setError: true);

        await Assert.That(returned).IsSameReferenceAs(problem);
        await Assert.That(EventTags(current)["exception.type"]).IsEqualTo("NotFound");
        await Assert.That(current.Status).IsEqualTo(ActivityStatusCode.Error);
    }

    [Test]
    public async Task AddToSpan_records_on_the_given_span()
    {
        var problem = Problem.New("NotFound");
        using var current = new Activity("current").Start();
        using var other = new Activity("other");

        var returned = problem.AddToSpan(other);

        await Assert.That(returned).IsSameReferenceAs(problem);
        await Assert.That(EventTags(other)["exception.type"]).IsEqualTo("NotFound");
        await Assert.That(current.Events).IsEmpty();
    }

    private static Dictionary<string, object?> EventTags(Activity activity) => activity.Events.Single().Tags.ToDictionary();
}
