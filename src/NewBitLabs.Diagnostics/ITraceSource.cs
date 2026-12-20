using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace NewBitLabs.Diagnostics;

/// <summary>
/// A type that emits traces, through the spans its <see cref="Trace"/> starts.
/// </summary>
public interface ITraceSource
{
    /// <summary>
    /// The <see cref="ActivitySource"/> starting the implementing type's spans.
    /// </summary>
    static abstract ActivitySource Trace { get; }
}

/// <summary>
/// Provides members starting spans from an <see cref="ITraceSource"/>'s <see cref="ITraceSource.Trace"/>.
/// </summary>
/// <remarks>
/// A span is <see langword="null"/> when nothing listens to the source or its sampler drops it. Its parent is
/// <c>parent</c>, or the current span when <c>parent</c> is <see langword="default"/>.
/// </remarks>
public static class ITraceSourceExtensions
{
    private const string delimiter = ".";

    /// <typeparam name="TTraceSource">The trace source type.</typeparam>
    extension<TTraceSource>(TTraceSource) where TTraceSource : ITraceSource
    {
        /// <summary>
        /// The current span, <see cref="Activity.Current"/>, of any source.
        /// </summary>
        public static Activity? CurrentSpan => Activity.Current;

        /// <summary>
        /// Starts a span named <paramref name="name"/>, the caller's member name by default.
        /// </summary>
        public static Activity? Span([CallerMemberName] string name = "", ActivityKind kind = ActivityKind.Internal, ActivityContext parent = default)
        {
            return TTraceSource.Trace.StartActivity(name, kind, parent);
        }

        /// <summary>
        /// Starts a span named <c>{prefix}.{name}</c>, <paramref name="name"/> being the caller's member name by default.
        /// </summary>
        public static Activity? SpanWithPrefix(string prefix, [CallerMemberName] string name = "", ActivityKind kind = ActivityKind.Internal, ActivityContext parent = default)
        {
            if (!TTraceSource.Trace.HasListeners())
            {
                return null;
            }

            return TTraceSource.Trace.StartActivity($"{prefix}{delimiter}{name}", kind, parent);
        }

        /// <summary>
        /// Starts a span named <c>{name}.{suffix}</c>, <paramref name="name"/> being the caller's member name by default.
        /// </summary>
        public static Activity? SpanWithSuffix(string suffix, [CallerMemberName] string name = "", ActivityKind kind = ActivityKind.Internal, ActivityContext parent = default)
        {
            if (!TTraceSource.Trace.HasListeners())
            {
                return null;
            }

            return TTraceSource.Trace.StartActivity($"{name}{delimiter}{suffix}", kind, parent);
        }
    }
}
