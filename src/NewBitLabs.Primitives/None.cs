using System.Text.Json.Serialization;
using NewBitLabs.Primitives.Serialization.Json;

namespace NewBitLabs.Primitives;

/// <summary>
/// No value: the empty case of <see cref="Option{T}"/>, and the value of a <see cref="Result{T}"/> that has none.
/// JSON: <c>null</c>.
/// </summary>
[JsonConverter(typeof(NoneJsonConverter))]
public readonly struct None : IEquatable<None>, IComparable<None>
{
    /// <summary>
    /// The only value.
    /// </summary>
    public static readonly None Value = new();

    /// <inheritdoc/>
    public int CompareTo(None other) => 0;

    /// <inheritdoc/>
    public override int GetHashCode() => 0;

    /// <inheritdoc/>
    public bool Equals(None other) => true;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is None;

    /// <summary>
    /// Always <see langword="true"/>: there is one value.
    /// </summary>
    public static bool operator ==(None first, None second) => true;

    /// <summary>
    /// Always <see langword="false"/>: there is one value.
    /// </summary>
    public static bool operator !=(None first, None second) => false;

    /// <summary>
    /// <c>None</c>.
    /// </summary>
    public override string ToString() => "None";
}
