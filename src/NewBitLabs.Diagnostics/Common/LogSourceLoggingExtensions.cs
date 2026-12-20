using Microsoft.Extensions.DependencyInjection;
using NewBitLabs.Diagnostics;

namespace Microsoft.Extensions.Logging;

/// <summary>
/// Provides members connecting <see cref="LogSource"/> to a service container's logging.
/// </summary>
public static class LogSourceLoggingExtensions
{
    /// <param name="logging">The container's logging, such as a host builder's <c>Logging</c>.</param>
    extension(ILoggingBuilder logging)
    {
        /// <summary>
        /// Writes every <see cref="LogSource"/>'s logs to the container's <see cref="ILoggerFactory"/> from when
        /// the container creates it until the container disposes it. See <see cref="LogSource.Use"/>.
        /// </summary>
        /// <remarks>
        /// Wraps the <see cref="ILoggerFactory"/> registered last: call it after anything that registers a factory of its
        /// own, which would otherwise replace it. Calling it again does nothing.
        /// </remarks>
        /// <exception cref="InvalidOperationException">No <see cref="ILoggerFactory"/> is registered.</exception>
        public ILoggingBuilder AddLogSources()
        {
            var services = logging.Services;
            var registered = services
                .LastOrDefault(static service => service.ServiceType == typeof(ILoggerFactory) && !service.IsKeyedService)
                ?? throw new InvalidOperationException($"No {nameof(ILoggerFactory)} is registered: add logging before {nameof(AddLogSources)}.");

            if (registered.ImplementationFactory?.Target is not Registration)
            {
                services[services.IndexOf(registered)] = ServiceDescriptor.Describe(typeof(ILoggerFactory), new Registration(registered).Create, registered.Lifetime);
            }

            return logging;
        }
    }

    private sealed class Registration(ServiceDescriptor registered)
    {
        public object Create(IServiceProvider provider)
        {
            var (factory, owned) = registered switch
            {
                { ImplementationInstance: ILoggerFactory instance } => (instance, false),
                { ImplementationFactory: { } create } => ((ILoggerFactory)create(provider), true),
                _ => ((ILoggerFactory)ActivatorUtilities.CreateInstance(provider, registered.ImplementationType!), true),
            };

            return new LogSourceLoggerFactory(factory, LogSource.Use(factory), owned);
        }
    }

    private sealed class LogSourceLoggerFactory(ILoggerFactory factory, IDisposable use, bool owned) : ILoggerFactory
    {
        public ILogger CreateLogger(string categoryName) => factory.CreateLogger(categoryName);

        public void AddProvider(ILoggerProvider provider) => factory.AddProvider(provider);

        public void Dispose()
        {
            use.Dispose();
            if (owned)
            {
                factory.Dispose();
            }
        }
    }
}
