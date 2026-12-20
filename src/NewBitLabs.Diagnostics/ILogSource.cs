namespace NewBitLabs.Diagnostics;

/// <summary>
/// A type that emits logs, through the methods of its <typeparamref name="TLogSource"/>.
/// </summary>
/// <typeparam name="TLogSource">The type holding the log methods.</typeparam>
public interface ILogSource<TLogSource> where TLogSource : LogSource
{
    /// <summary>
    /// The one <typeparamref name="TLogSource"/> of the implementing type.
    /// </summary>
    static abstract TLogSource Log { get; }
}
