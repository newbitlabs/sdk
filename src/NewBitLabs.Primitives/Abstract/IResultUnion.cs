using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace NewBitLabs.Primitives.Abstract;

/// <summary>
/// A <see cref="Result{T}"/> of any <c>T</c>.
/// </summary>
public interface IResultUnion : IUnion
{
    /// <summary>
    /// <see langword="true"/> when the result is ok.
    /// </summary>
    bool IsOk();

    /// <summary>
    /// <see langword="true"/> when the result is a problem.
    /// </summary>
    bool IsEr();

    /// <summary>
    /// <see langword="true"/> with the problem when the result is one.
    /// </summary>
    bool IsEr([NotNullWhen(true)] out Problem? problem);
}

/// <summary>
/// A result type creating itself from a problem, for code generic over the result type.
/// </summary>
/// <typeparam name="TSelf">The result type.</typeparam>
public interface IResultUnion<TSelf> : IResultUnion where TSelf : IResultUnion<TSelf>
{
    /// <summary>
    /// A result of <paramref name="problem"/>.
    /// </summary>
    static abstract TSelf CreateEr(Problem problem);
}
