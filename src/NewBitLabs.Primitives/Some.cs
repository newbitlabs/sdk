namespace NewBitLabs.Primitives;

/// <summary>
/// The value case of <see cref="Result{T}"/> and <see cref="Option{T}"/>.
/// </summary>
/// <param name="Value">The value.</param>
public readonly record struct Some<T>(T Value) where T : notnull
{
    /// <inheritdoc/>
    public override string? ToString()
    {
        return Value?.ToString();
    }

    /// <summary>
    /// Wraps <paramref name="value"/>.
    /// </summary>
    public static implicit operator Some<T>(T value) => new(value);

    /// <summary>
    /// Unwraps <paramref name="some"/>.
    /// </summary>
    public static implicit operator T(Some<T> some) => some.Value;
}
