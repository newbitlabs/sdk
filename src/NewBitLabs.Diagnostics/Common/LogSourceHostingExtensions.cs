using Microsoft.Extensions.Logging;
using NewBitLabs.Diagnostics;

namespace Microsoft.Extensions.Hosting;

/// <summary>
/// Provides members connecting <see cref="LogSource"/> to a host's logging.
/// </summary>
public static class LogSourceHostingExtensions
{
    /// <typeparam name="TBuilder">The host builder's type.</typeparam>
    /// <param name="builder">The host builder.</param>
    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        /// Writes every <see cref="LogSource"/>'s logs to the host's <see cref="ILoggerFactory"/>: <c>builder.Logging.AddLogSources()</c>.
        /// </summary>
        /// <returns>The host builder.</returns>
        public TBuilder AddLogSources()
        {
            builder.Logging.AddLogSources();

            return builder;
        }
    }
}
