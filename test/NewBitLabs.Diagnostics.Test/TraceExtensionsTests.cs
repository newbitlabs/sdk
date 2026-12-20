using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace NewBitLabs.Diagnostics.Test;

/// <summary>
/// <see cref="TraceExtensions"/>: chained tags, links and status on an <see cref="Activity"/>, nothing on <see langword="null"/>.
/// </summary>
public sealed class TraceExtensionsTests
{
    [Test]
    public async Task WithTag_with_a_key_keeps_key_and_value_in_order()
    {
        using var activity = new Activity("test");
        var value = "v";
        string? none = null;

        activity.WithTag("text", value).WithTag("number", 5).WithTag("none", none);

        await Assert.That(activity.GetTagItem("text")).IsEqualTo("v");
        await Assert.That(activity.GetTagItem("number")).IsEqualTo(5L);
        await Assert.That(activity.TagObjects.Select(tag => tag.Key)).IsEquivalentTo(["text", "number", "none"]);
    }

    [Test]
    public async Task WithTag_keeps_exported_types_and_widens_smaller_numbers()
    {
        using var activity = new Activity("test");
        int? attempt = 2;
        int? none = null;

        activity
            .WithTag("bool", true)
            .WithTag("long", 5L)
            .WithTag("double", 1.5)
            .WithTag("int", 1)
            .WithTag("byte", (byte)1)
            .WithTag("sbyte", (sbyte)-1)
            .WithTag("short", (short)2)
            .WithTag("ushort", (ushort)3)
            .WithTag("uint", 4u)
            .WithTag("float", 1.5f)
            .WithTag("attempt", attempt)
            .WithTag("none", none);

        await Assert.That(activity.GetTagItem("bool") is true).IsTrue();
        await Assert.That(activity.GetTagItem("long")).IsEqualTo(5L);
        await Assert.That(activity.GetTagItem("double")).IsEqualTo(1.5);
        await Assert.That(activity.GetTagItem("int")).IsEqualTo(1L);
        await Assert.That(activity.GetTagItem("byte")).IsEqualTo(1L);
        await Assert.That(activity.GetTagItem("sbyte")).IsEqualTo(-1L);
        await Assert.That(activity.GetTagItem("short")).IsEqualTo(2L);
        await Assert.That(activity.GetTagItem("ushort")).IsEqualTo(3L);
        await Assert.That(activity.GetTagItem("uint")).IsEqualTo(4L);
        await Assert.That(activity.GetTagItem("float")).IsEqualTo(1.5);
        await Assert.That(activity.GetTagItem("attempt")).IsEqualTo(2L);
        await Assert.That(activity.GetTagItem("none")).IsNull();
    }

    [Test]
    public async Task WithTag_formats_char_ulong_and_formattables_invariantly()
    {
        using var activity = new Activity("test");
        var id = Guid.Parse("5b0a0e8e-6a3c-4c1e-9d3a-2f9a9b1c7e11");
        var at = new DateTimeOffset(2026, 12, 19, 10, 30, 15, 123, TimeSpan.FromHours(2));
        DateTime? when = new DateTime(2026, 12, 19, 8, 30, 15, DateTimeKind.Utc);
        DateTime? never = null;
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            activity
                .WithTag("char", 'a')
                .WithTag("ulong", ulong.MaxValue)
                .WithTag("decimal", 1.5m)
                .WithTag("id", id)
                .WithTag("at", at, "O")
                .WithTag("day", DayOfWeek.Monday)
                .WithTag("when", when)
                .WithTag("never", never)
                .WithTag("date", DateOnly.FromDateTime(when.Value))
                .WithTag("short", at, "yyyy-MM-dd");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        await Assert.That(activity.GetTagItem("char")).IsEqualTo("a");
        await Assert.That(activity.GetTagItem("ulong")).IsEqualTo("18446744073709551615");
        await Assert.That(activity.GetTagItem("decimal")).IsEqualTo("1.5");
        await Assert.That(activity.GetTagItem("id")).IsEqualTo("5b0a0e8e-6a3c-4c1e-9d3a-2f9a9b1c7e11");
        await Assert.That(activity.GetTagItem("at")).IsEqualTo("2026-12-19T10:30:15.1230000+02:00");
        await Assert.That(activity.GetTagItem("day")).IsEqualTo("Monday");
        await Assert.That(activity.GetTagItem("when")).IsEqualTo("2026-12-19T08:30:15.0000000Z");
        await Assert.That(activity.GetTagItem("never")).IsNull();
        await Assert.That(activity.GetTagItem("date")).IsEqualTo("2026-12-19");
        await Assert.That(activity.GetTagItem("short")).IsEqualTo("2026-12-19");
    }

    [Test]
    public async Task WithTags_keeps_exported_arrays_and_widens_smaller_numbers()
    {
        using var activity = new Activity("test");
        string[] names = ["a", "b"];
        List<double> prices = [1.5];
        byte[] bytes = [1, 2];
        float[] ratios = [0.5f];

        activity
            .WithTags("names", names)
            .WithTags("ids", [1, 2])
            .WithTags("totals", [5L])
            .WithTags("prices", [.. prices])
            .WithTags("flags", [true])
            .WithTags("bytes", bytes)
            .WithTags("sbytes", [(sbyte)-1])
            .WithTags("shorts", [(short)2])
            .WithTags("ushorts", [(ushort)3])
            .WithTags("uints", [4u])
            .WithTags("ratios", ratios);

        await Assert.That(activity.GetTagItem("names")).IsTypeOf<string[]>().And.IsEquivalentTo(names);
        await Assert.That(activity.GetTagItem("ids")).IsTypeOf<int[]>().And.IsEquivalentTo([1, 2]);
        await Assert.That(activity.GetTagItem("totals")).IsTypeOf<long[]>().And.IsEquivalentTo([5L]);
        await Assert.That(activity.GetTagItem("prices")).IsTypeOf<double[]>().And.IsEquivalentTo([1.5]);
        await Assert.That(activity.GetTagItem("flags")).IsTypeOf<bool[]>().And.IsEquivalentTo([true]);
        await Assert.That(activity.GetTagItem("bytes")).IsTypeOf<byte[]>().And.IsEquivalentTo(bytes);
        await Assert.That(activity.GetTagItem("sbytes")).IsTypeOf<long[]>().And.IsEquivalentTo([-1L]);
        await Assert.That(activity.GetTagItem("shorts")).IsTypeOf<long[]>().And.IsEquivalentTo([2L]);
        await Assert.That(activity.GetTagItem("ushorts")).IsTypeOf<long[]>().And.IsEquivalentTo([3L]);
        await Assert.That(activity.GetTagItem("uints")).IsTypeOf<long[]>().And.IsEquivalentTo([4L]);
        await Assert.That(activity.GetTagItem("ratios")).IsTypeOf<double[]>().And.IsEquivalentTo([0.5]);
    }

    [Test]
    public async Task WithTags_formats_other_arrays_invariantly()
    {
        using var activity = new Activity("test");
        ulong[] large = [ulong.MaxValue];
        DateTimeOffset[] times = [new(2026, 12, 19, 10, 30, 15, TimeSpan.Zero)];

        activity
            .WithTags("large", large)
            .WithTags("days", [DayOfWeek.Monday])
            .WithTags("times", times)
            .WithTags("prices", [1.5m]);

        await Assert.That(activity.GetTagItem("large")).IsTypeOf<string[]>().And.IsEquivalentTo(["18446744073709551615"]);
        await Assert.That(activity.GetTagItem("days")).IsTypeOf<string[]>().And.IsEquivalentTo(["Monday"]);
        await Assert.That(activity.GetTagItem("times")).IsTypeOf<string[]>().And.IsEquivalentTo(["2026-12-19T10:30:15.0000000+00:00"]);
        await Assert.That(activity.GetTagItem("prices")).IsTypeOf<string[]>().And.IsEquivalentTo(["1.5"]);
    }

    [Test]
    public async Task WithTagJson_serializes_with_web_options_by_default()
    {
        using var activity = new Activity("test");
        var order = new { OrderId = 7 };

        activity.WithTagJson("order", order);

        await Assert.That(activity.GetTagItem("order")).IsEqualTo("""{"orderId":7}""");
    }

    [Test]
    public async Task WithTagJson_uses_the_given_options()
    {
        using var activity = new Activity("test");
        var order = new { OrderId = 7 };

        activity.WithTagJson("order", order, JsonSerializerOptions.Default);

        await Assert.That(activity.GetTagItem("order")).IsEqualTo("""{"OrderId":7}""");
    }

    [Test]
    public async Task WithTagJson_serializes_with_the_type_info()
    {
        using var activity = new Activity("test");
        var order = new TestOrder(7);

        activity.WithTagJson("order", order, TraceJson.Default.TestOrder);

        await Assert.That(activity.GetTagItem("order")).IsEqualTo("""{"orderId":7}""");
    }

    [Test]
    public async Task WithLink_adds_a_link_to_the_context()
    {
        using var activity = new Activity("test");
        var context = new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);

        activity.WithLink(context);

        await Assert.That(activity.Links.Select(link => link.Context)).IsEquivalentTo([context]);
    }

    [Test]
    public async Task WithLink_to_default_adds_nothing()
    {
        using var activity = new Activity("test");

        activity.WithLink(default);

        await Assert.That(activity.Links).IsEmpty();
    }

    [Test]
    public async Task WithStatus_sets_the_status()
    {
        using var ok = new Activity("ok");
        using var error = new Activity("error");

        ok.WithStatus(ActivityStatusCode.Ok);
        error.WithStatus(ActivityStatusCode.Error, "failed");

        await Assert.That(ok.Status).IsEqualTo(ActivityStatusCode.Ok);
        await Assert.That(error.Status).IsEqualTo(ActivityStatusCode.Error);
        await Assert.That(error.StatusDescription).IsEqualTo("failed");
    }

    [Test]
    public async Task WithStatusOk_and_WithStatusError_set_the_status()
    {
        using var ok = new Activity("ok");
        using var error = new Activity("error");

        ok.WithStatusOk();
        error.WithStatusError("failed");

        await Assert.That(ok.Status).IsEqualTo(ActivityStatusCode.Ok);
        await Assert.That(error.Status).IsEqualTo(ActivityStatusCode.Error);
        await Assert.That(error.StatusDescription).IsEqualTo("failed");
    }

    [Test]
    public async Task A_chain_returns_the_activity()
    {
        using var activity = new Activity("test");
        var count = 3;

        Activity chained = activity
            .WithTag("key", "value")
            .WithTag("count", count)
            .WithTagJson("count", count)
            .WithLink(default)
            .WithStatusOk();

        await Assert.That(chained).IsSameReferenceAs(activity);
    }

    [Test]
    public async Task A_chain_on_null_does_nothing()
    {
        Activity? activity = null;
        var count = 3;
        var order = new TestOrder(7);
        var context = new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);

        var chained = activity
            .WithTag("key", "value")
            .WithTag("number", count)
            .WithTag("day", DayOfWeek.Monday)
            .WithTags("ids", [1])
            .WithTags("days", [DayOfWeek.Monday])
            .WithTagJson("order", order, TraceJson.Default.TestOrder)
            .WithTagJson("count", count)
            .WithLink(context)
            .WithStatusOk()
            .WithStatusError()
            .WithStatus(ActivityStatusCode.Unset);

        await Assert.That(chained).IsNull();
    }
}
