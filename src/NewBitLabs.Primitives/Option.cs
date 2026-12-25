using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using NewBitLabs.Primitives.Serialization.Json;

namespace NewBitLabs.Primitives;

/// <summary>
/// A value that may be missing: a <see cref="Some{T}"/> or <see cref="None"/>.
/// </summary>
/// <remarks>
/// <para>
/// A union: <c>switch</c> and <c>is</c> match its cases exhaustively, without boxing:
/// <c>option switch { Some&lt;int&gt; some => …, None => … }</c>.
/// </para>
/// <para>
/// <c>default</c> and <see langword="null"/> convert to <see cref="None"/>. Two options are equal when both are
/// <see cref="None"/>, or both hold equal values. JSON: the value, or <c>null</c>.
/// </para>
/// </remarks>
/// <typeparam name="T">The type of the value.</typeparam>
[Union]
[JsonConverter(typeof(OptionJsonConverter<>))]
public readonly struct Option<T> : IUnion, IEquatable<Option<T>> where T : notnull
{
    private readonly T some;
    private readonly bool isSome;

    /// <summary>
    /// An option of <paramref name="some"/>; <see cref="None"/> when its value is <see langword="null"/>.
    /// </summary>
    public Option(Some<T> some)
    {
        this.some = some.Value;
        isSome = some.Value is not null;
    }

    /// <summary>
    /// An empty option.
    /// </summary>
    public Option(None none)
    {
        some = default!;
        isSome = false;
    }

    /// <summary>
    /// Always <see langword="true"/>: <c>default</c> is <see cref="None"/>.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool HasValue => true;

    /// <summary>
    /// The case, boxed. Pattern matching uses <c>TryGetValue</c> instead.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object Value => isSome ? new Some<T>(some) : None.Value;

    /// <summary>
    /// <see langword="true"/> with the value case when the option has a value.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool TryGetValue(out Some<T> some)
    {
        some = new Some<T>(this.some);
        return isSome;
    }

    /// <summary>
    /// <see langword="true"/> with <see cref="None.Value"/> when the option is empty.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool TryGetValue(out None none)
    {
        none = None.Value;
        return !isSome;
    }

    /// <summary>
    /// <see langword="true"/> when the option has a value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSome()
    {
        return isSome;
    }

    /// <summary>
    /// <see langword="true"/> with the value when the option has one.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSome([NotNullWhen(true)] out T? value)
    {
        value = isSome ? some : default;
        return isSome;
    }

    /// <summary>
    /// <see langword="true"/> when the option is empty.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNone()
    {
        return !isSome;
    }

    /// <summary>
    /// The value <paramref name="some"/> returns for the value, or <paramref name="none"/>'s when empty.
    /// </summary>
    public TTo Match<TTo>(Func<T, TTo> some, Func<TTo> none)
    {
        ArgumentNullException.ThrowIfNull(some);
        ArgumentNullException.ThrowIfNull(none);
        return isSome ? some(this.some) : none();
    }

    /// <summary>
    /// An ok result of the value, or <paramref name="problem"/> when empty.
    /// </summary>
    public Result<T> ToResult(Problem problem)
    {
        ArgumentNullException.ThrowIfNull(problem);
        return isSome ? some : problem;
    }

    /// <inheritdoc/>
    public bool Equals(Option<T> other)
    {
        return isSome == other.isSome && (!isSome || EqualityComparer<T>.Default.Equals(some, other.some));
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is Option<T> other && Equals(other);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return isSome ? HashCode.Combine(true, some) : 0;
    }

    /// <summary>
    /// The value's text, or <c>None</c>.
    /// </summary>
    public override string? ToString()
    {
        return isSome ? some.ToString() : None.Value.ToString();
    }

    /// <summary>
    /// <see langword="true"/> when <paramref name="left"/> equals <paramref name="right"/>.
    /// </summary>
    public static bool operator ==(Option<T> left, Option<T> right) => left.Equals(right);

    /// <summary>
    /// <see langword="true"/> when <paramref name="left"/> does not equal <paramref name="right"/>.
    /// </summary>
    public static bool operator !=(Option<T> left, Option<T> right) => !left.Equals(right);

    /// <summary>
    /// An option of <paramref name="value"/>; <see cref="None"/> when it is <see langword="null"/>.
    /// </summary>
    public static implicit operator Option<T>(T? value) => new(new Some<T>(value!));

    /// <summary>
    /// An option of <paramref name="some"/>; <see cref="None"/> when its value is <see langword="null"/>.
    /// </summary>
    public static implicit operator Option<T>(Some<T> some) => new(some);

    /// <summary>
    /// An empty option.
    /// </summary>
    public static implicit operator Option<T>(None none) => new(none);
}

/// <summary>
/// Creates <see cref="Option{T}"/>s.
/// </summary>
public static class Option
{
    /// <param name="value">The value.</param>
    extension<T>(T? value) where T : struct
    {
        /// <summary>
        /// An option of the value; <see cref="None"/> when it has none.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Option<T> ToOption()
        {
            return value is { } some ? some : None.Value;
        }
    }
}
