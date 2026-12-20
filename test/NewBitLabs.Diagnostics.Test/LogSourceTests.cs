using System.Globalization;
using Microsoft.Extensions.Logging;

namespace NewBitLabs.Diagnostics.Test;

/// <summary>
/// <see cref="LogSource"/>'s log methods: the line, its template and values, per level.
/// </summary>
[NotInParallel(nameof(LogSource))]
public sealed class LogSourceTests
{
    private const string originalFormat = "{OriginalFormat}";

    [Test]
    public async Task Interpolated_names_each_value_after_its_expression()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);
        var emailId = 42;
        var provider = "smtp";

        TestLogs.Log.Info($"Sent {emailId} through {provider}");

        var entry = capture.Entries.Single();
        await Assert.That(entry.Category).IsEqualTo(TestLogs.Category);
        await Assert.That(entry.Message).IsEqualTo("Sent 42 through smtp");
        await Assert.That(entry[originalFormat]).IsEqualTo("Sent {emailId} through {provider}");
        await Assert.That(entry["emailId"]).IsEqualTo(42);
        await Assert.That(entry["provider"]).IsEqualTo("smtp");
    }

    [Test]
    public async Task Interpolated_names_a_complex_expression_with_template_safe_characters()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);
        int a = 1, b = 2;
        var ok = true;

        TestLogs.Log.Info($"Max {Math.Max(a, b)} pick {(ok ? a : b)}");

        var entry = capture.Entries.Single();
        await Assert.That(entry.Message).IsEqualTo("Max 2 pick 1");
        await Assert.That(entry[originalFormat]).IsEqualTo("Max {Math.Max_a__b_} pick {ok___a___b}");
        await Assert.That(entry["Math.Max_a__b_"]).IsEqualTo(2);
        await Assert.That(entry["ok___a___b"]).IsEqualTo(1);
    }

    [Test]
    public async Task Interpolated_keeps_the_format_in_the_template()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);
        var amount = 1.5m;

        TestLogs.Log.Info($"Paid {amount:F2}");

        var entry = capture.Entries.Single();
        await Assert.That(entry.Message).IsEqualTo("Paid 1.50");
        await Assert.That(entry[originalFormat]).IsEqualTo("Paid {amount:F2}");
    }

    [Test]
    public async Task Interpolated_formats_with_the_invariant_culture()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            var amount = 1.5;

            TestLogs.Log.Info($"Paid {amount}");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        await Assert.That(capture.Entries.Single().Message).IsEqualTo("Paid 1.5");
    }

    [Test]
    public async Task Interpolated_formats_a_date_without_a_format_as_iso_8601()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);
        var at = new DateTimeOffset(2026, 12, 19, 10, 30, 15, 123, TimeSpan.FromHours(2));
        var day = at;

        TestLogs.Log.Info($"Retry at {at}, on {day:yyyy-MM-dd}");

        var entry = capture.Entries.Single();
        await Assert.That(entry.Message).IsEqualTo("Retry at 2026-12-19T10:30:15.1230000+02:00, on 2026-12-19");
        await Assert.That(entry[originalFormat]).IsEqualTo("Retry at {at}, on {day:yyyy-MM-dd}");
        await Assert.That(entry["at"]).IsEqualTo(at);
    }

    [Test]
    public async Task Interpolated_escapes_literal_braces_in_the_template()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);
        var value = 1;

        TestLogs.Log.Info($"Set {{x}} to {value}");

        var entry = capture.Entries.Single();
        await Assert.That(entry.Message).IsEqualTo("Set {x} to 1");
        await Assert.That(entry[originalFormat]).IsEqualTo("Set {{x}} to {value}");
    }

    [Test]
    public async Task Interpolated_skips_its_values_when_the_level_is_disabled()
    {
        var capture = new LogCapture(LogLevel.Information);
        using var _ = LogSource.Use(capture.Factory);
        var evaluated = 0;

        TestLogs.Log.Debug($"Value {++evaluated}");

        await Assert.That(evaluated).IsEqualTo(0);
        await Assert.That(capture.Entries).IsEmpty();
    }

    [Test]
    public async Task Each_method_logs_at_its_level()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);
        var log = TestLogs.Log;

        log.Trace($"x");
        log.Debug($"x");
        log.Info($"x");
        log.Warn($"x");
        log.Error($"x");
        log.Fatal($"x");
        log.Trace("x");
        log.Debug("x");
        log.Info("x");
        log.Warn("x");
        log.Error("x");
        log.Fatal("x");

        LogLevel[] levels = [LogLevel.Trace, LogLevel.Debug, LogLevel.Information, LogLevel.Warning, LogLevel.Error, LogLevel.Critical];
        await Assert.That(capture.Entries.Select(entry => entry.Level)).IsEquivalentTo([.. levels, .. levels]);
    }

    [Test]
    public async Task Exception_overloads_log_the_exception()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);
        var log = TestLogs.Log;
        var exception = new InvalidOperationException();

        log.Warn(exception, $"x");
        log.Error(exception, $"x");
        log.Fatal(exception, $"x");
        log.Warn(exception, "x");
        log.Error(exception, "x");
        log.Fatal(exception, "x");

        await Assert.That(capture.Entries.Select(entry => entry.Exception)).IsEquivalentTo(Enumerable.Repeat(exception, 6));
    }

    [Test]
    public async Task Template_logs_the_logger_extensions_form()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);

        TestLogs.Log.Warn("Retry {Attempt}", 3);

        var entry = capture.Entries.Single();
        await Assert.That(entry.Message).IsEqualTo("Retry 3");
        await Assert.That(entry[originalFormat]).IsEqualTo("Retry {Attempt}");
        await Assert.That(entry["Attempt"]).IsEqualTo(3);
    }

    [Test]
    public async Task Generated_methods_log_through_the_own_field()
    {
        var capture = new LogCapture();
        using var _ = LogSource.Use(capture.Factory);

        TestLogs.Log.Generated(2);

        var entry = capture.Entries.Single();
        await Assert.That(entry.Category).IsEqualTo(TestLogs.Category);
        await Assert.That(entry.Message).IsEqualTo("Generated 2");
    }
}
