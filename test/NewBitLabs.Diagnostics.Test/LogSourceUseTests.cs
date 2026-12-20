using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace NewBitLabs.Diagnostics.Test;

/// <summary>
/// <see cref="LogSource.Use"/> and <c>AddLogSources</c>: which factory receives the logs, and when it is let go.
/// </summary>
[NotInParallel(nameof(LogSource))]
public sealed class LogSourceUseTests
{
    [Test]
    public async Task Disposing_goes_back_to_logging_nowhere()
    {
        var capture = new LogCapture();

        LogSource.Use(capture.Factory).Dispose();
        TestLogs.Log.Info($"x");

        await Assert.That(capture.Entries).IsEmpty();
    }

    [Test]
    public async Task The_last_factory_wins()
    {
        var first = new LogCapture();
        var second = new LogCapture();
        using var firstUse = LogSource.Use(first.Factory);
        using var secondUse = LogSource.Use(second.Factory);

        TestLogs.Log.Info($"x");

        await Assert.That(first.Entries).IsEmpty();
        await Assert.That(second.Entries).Count().IsEqualTo(1);
    }

    [Test]
    public async Task Disposing_a_replaced_factory_keeps_the_current_one()
    {
        var first = new LogCapture();
        var second = new LogCapture();
        var firstUse = LogSource.Use(first.Factory);
        using var secondUse = LogSource.Use(second.Factory);

        firstUse.Dispose();
        TestLogs.Log.Info($"x");

        await Assert.That(second.Entries).Count().IsEqualTo(1);
    }

    [Test]
    public async Task Disposing_twice_keeps_a_later_factory()
    {
        var first = new LogCapture();
        var second = new LogCapture();
        var firstUse = LogSource.Use(first.Factory);
        firstUse.Dispose();
        using var secondUse = LogSource.Use(second.Factory);

        firstUse.Dispose();
        TestLogs.Log.Info($"x");

        await Assert.That(second.Entries).Count().IsEqualTo(1);
    }

    [Test]
    public async Task A_logger_follows_the_factory_in_use()
    {
        var first = new LogCapture();
        var second = new LogCapture();
        var logger = TestLogs.Logger("Follows");

        using (LogSource.Use(first.Factory))
        {
            logger.LogInformation("first");
        }
        using (LogSource.Use(second.Factory))
        {
            logger.LogInformation("second");
        }

        await Assert.That(first.Entries.Single().Message).IsEqualTo("first");
        await Assert.That(second.Entries.Single().Message).IsEqualTo("second");
        await Assert.That(second.Entries.Single().Category).IsEqualTo("Follows");
    }

    [Test]
    public async Task Use_with_null_throws()
    {
        await Assert.That(() => LogSource.Use(null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task A_category_has_one_logger()
    {
        await Assert.That(TestLogs.Logger("One")).IsSameReferenceAs(TestLogs.Logger("One"));
    }

    [Test]
    public async Task A_disposed_factory_is_not_kept_alive()
    {
        var factory = UseAndDispose();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        await Assert.That(factory.IsAlive).IsFalse();
    }

    [Test]
    public async Task AddLogSources_logs_from_hosted_services_registered_before_it()
    {
        var capture = new LogCapture();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Logging.AddProvider(capture).SetMinimumLevel(LogLevel.Trace);
        builder.Services.AddHostedService<StartLogger>();
        builder.AddLogSources();
        using var host = builder.Build();

        await host.StartAsync();
        await host.StopAsync();

        await Assert.That(Logged(capture)).Contains("Started");
    }

    [Test]
    public async Task AddLogSources_logs_nowhere_once_the_host_is_disposed()
    {
        var capture = new LogCapture();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Logging.AddProvider(capture).SetMinimumLevel(LogLevel.Trace).AddLogSources();
        var host = builder.Build();

        host.Dispose();
        TestLogs.Log.Info($"After");

        await Assert.That(Logged(capture)).IsEmpty();
    }

    [Test]
    public async Task AddLogSources_logs_from_a_container_without_a_host()
    {
        var capture = new LogCapture();
        var provider = new ServiceCollection()
            .AddLogging(logging => logging.AddProvider(capture).SetMinimumLevel(LogLevel.Trace).AddLogSources())
            .BuildServiceProvider();

        provider.GetRequiredService<ILoggerFactory>();
        TestLogs.Log.Info($"Before");
        provider.Dispose();
        TestLogs.Log.Info($"After");

        await Assert.That(Logged(capture)).IsEquivalentTo(["Before"]);
    }

    [Test]
    public async Task AddLogSources_does_not_dispose_a_registered_instance()
    {
        var capture = new LogCapture();
        var services = new ServiceCollection().AddSingleton(capture.Factory);
        new Logging(services).AddLogSources();
        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<ILoggerFactory>();

        provider.Dispose();
        capture.Factory.CreateLogger("Kept").LogInformation("Kept");

        await Assert.That(Logged(capture, "Kept")).IsEquivalentTo(["Kept"]);
    }

    [Test]
    public async Task AddLogSources_twice_does_nothing()
    {
        var services = new ServiceCollection().AddLogging();
        var logging = new Logging(services);
        logging.AddLogSources();
        var added = services.Single(service => service.ServiceType == typeof(ILoggerFactory));

        logging.AddLogSources();

        await Assert.That(services.Single(service => service.ServiceType == typeof(ILoggerFactory))).IsSameReferenceAs(added);
    }

    [Test]
    public async Task AddLogSources_without_logging_throws()
    {
        await Assert.That(() => new Logging(new ServiceCollection()).AddLogSources()).Throws<InvalidOperationException>();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference UseAndDispose()
    {
        var capture = new LogCapture();
        var use = LogSource.Use(capture.Factory);
        TestLogs.Log.Info($"x");
        use.Dispose();

        return new WeakReference(capture.Factory);
    }

    private static IEnumerable<string> Logged(LogCapture capture, string category = TestLogs.Category)
    {
        return capture.Entries.Where(entry => entry.Category == category).Select(entry => entry.Message);
    }
}
