using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using NewBitLabs.Primitives.Abstract;
using NewBitLabs.Primitives.Common;
using NewBitLabs.Primitives.Serialization.Json;

namespace NewBitLabs.Primitives;

/// <summary>
/// The outcome of an operation: a <see cref="Some{T}"/> or a <see cref="Problem"/>.
/// </summary>
/// <remarks>
/// <para>
/// A union: <c>switch</c> and <c>is</c> match its cases exhaustively, without boxing, through <see cref="HasValue"/>
/// and the <c>TryGetValue</c> overloads: <c>result switch { Some&lt;int&gt; some => …, Problem problem => … }</c>.
/// </para>
/// <para>
/// <c>default</c> holds <see cref="Problem.Uninitialized"/>. Two results are equal when both are ok with equal
/// values, or both are problems of the same <see cref="Problem.Type"/>. JSON: <c>{"ok": value}</c> or
/// <c>{"er": problem}</c>.
/// </para>
/// </remarks>
/// <typeparam name="T">The type of the ok value.</typeparam>
[Union]
[JsonConverter(typeof(ResultJsonConverter<>))]
public readonly struct Result<T> : IResultUnion<Result<T>>, IEquatable<Result<T>> where T : notnull
{
    private readonly T ok;
    private readonly Problem? er;
    private readonly bool isOk;

    /// <summary>
    /// An ok result of <paramref name="ok"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException">The value of <paramref name="ok"/> is <see langword="null"/>.</exception>
    public Result(Some<T> ok)
    {
        if (ok.Value is null)
        {
            throw new ArgumentNullException(nameof(ok), "An ok result needs a value; return Option<T> or a problem instead.");
        }
        this.ok = ok.Value;
        er = null;
        isOk = true;
    }

    /// <summary>
    /// A result of <paramref name="er"/>.
    /// </summary>
    public Result(Problem er)
    {
        ArgumentNullException.ThrowIfNull(er);
        ok = default!;
        this.er = er;
        isOk = false;
    }

    /// <summary>
    /// Always <see langword="true"/>: <c>default</c> holds <see cref="Problem.Uninitialized"/>.
    /// </summary>
    public bool HasValue => true;

    /// <summary>
    /// The case, boxed when ok. Pattern matching uses <c>TryGetValue</c> instead.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object Value => isOk ? new Some<T>(ok) : Er;

    private Problem Er => er ?? Problem.Uninitialized;

    /// <summary>
    /// <see langword="true"/> with the ok case when the result is ok.
    /// </summary>
    public bool TryGetValue(out Some<T> ok)
    {
        ok = new Some<T>(this.ok);
        return isOk;
    }

    /// <summary>
    /// <see langword="true"/> with the problem when the result is one.
    /// </summary>
    public bool TryGetValue([NotNullWhen(true)] out Problem? er)
    {
        er = isOk ? null : Er;
        return !isOk;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOk()
    {
        return isOk;
    }

    /// <summary>
    /// <see langword="true"/> with the value when the result is ok.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOk([NotNullWhen(true)] out T? value)
    {
        value = isOk ? ok : default;
        return isOk;
    }

    /// <summary>
    /// <see langword="true"/> with the value when the result is ok; otherwise <see langword="false"/> with the problem.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOk([NotNullWhen(true)] out T? value, [NotNullWhen(false)] out Problem? problem)
    {
        value = isOk ? ok : default;
        problem = isOk ? null : Er;
        return isOk;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsEr()
    {
        return !isOk;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsEr([NotNullWhen(true)] out Problem? problem)
    {
        problem = isOk ? null : Er;
        return !isOk;
    }

    /// <summary>
    /// <see langword="true"/> with the problem when the result is one; otherwise <see langword="false"/> with the value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsEr([NotNullWhen(true)] out Problem? problem, [NotNullWhen(false)] out T? value)
    {
        value = isOk ? ok : default;
        problem = isOk ? null : Er;
        return !isOk;
    }

    /// <summary>
    /// Deconstructs into the value when ok, or the problem; only one of the two is set.
    /// </summary>
    public void Deconstruct(out T? value, out Problem? problem)
    {
        IsOk(out value, out problem);
    }

    /// <inheritdoc/>
    public static Result<T> CreateEr(Problem problem)
    {
        return new(problem);
    }

    /// <inheritdoc/>
    public bool Equals(Result<T> other)
    {
        return (isOk, other.isOk) switch
        {
            (true, true) => EqualityComparer<T>.Default.Equals(ok, other.ok),
            (false, false) => Er.Equals(other.Er),
            _ => false,
        };
    }

    /// <summary>
    /// <see langword="true"/> when the result is ok with a value equal to <paramref name="other"/>.
    /// </summary>
    public bool Equals(T? other)
    {
        return isOk && other is not null && EqualityComparer<T>.Default.Equals(ok, other);
    }

    /// <summary>
    /// <see langword="true"/> when the result is a problem of the same type as <paramref name="other"/>.
    /// </summary>
    public bool Equals(Problem? other)
    {
        return !isOk && Er.Equals(other);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is Result<T> other && Equals(other);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return isOk ? HashCode.Combine(true, ok) : HashCode.Combine(false, Er);
    }

    /// <inheritdoc/>
    public override string? ToString()
    {
        return isOk ? ok.ToString() : Er.ToString();
    }

    /// <summary>
    /// <see langword="true"/> when <paramref name="left"/> equals <paramref name="right"/>.
    /// </summary>
    public static bool operator ==(Result<T> left, Result<T> right) => left.Equals(right);

    /// <summary>
    /// <see langword="true"/> when <paramref name="left"/> does not equal <paramref name="right"/>.
    /// </summary>
    public static bool operator !=(Result<T> left, Result<T> right) => !left.Equals(right);

    /// <summary>
    /// An ok result of <paramref name="value"/>.
    /// </summary>
    public static implicit operator Result<T>(T value) => new(new Some<T>(value));

    /// <summary>
    /// An ok result of <paramref name="ok"/>.
    /// </summary>
    public static implicit operator Result<T>(Some<T> ok) => new(ok);

    /// <summary>
    /// A result of <paramref name="problem"/>.
    /// </summary>
    public static implicit operator Result<T>(Problem problem) => new(problem);

    /// <summary>
    /// A result of the problem of <paramref name="exception"/>.
    /// </summary>
    public static implicit operator Result<T>(Exception exception) => new(Problem.New(exception));
}

/// <summary>
/// Creates <see cref="Result{T}"/>s, from values or from code that may throw, and chains them.
/// </summary>
/// <remarks>
/// <c>From</c> and <c>Then</c> turn an exception into its problem. Each delegate-taking member has an overload with a
/// <c>state</c> argument, so the delegate can be <see langword="static"/>. A delegate or method returning a
/// <see cref="ValueTask{TResult}"/> picks the <see cref="ValueTask{TResult}"/> overload; an <see langword="async"/>
/// lambda, which converts to both task types, picks the <see cref="Task{TResult}"/> one unless its argument is named
/// <c>valueTask:</c>.
/// </remarks>
public static class Result
{
    /// <summary>
    /// The ok case of <paramref name="value"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Some<T> Ok<T>(T value) where T : notnull
    {
        return new(value);
    }

    /// <summary>
    /// The ok case of <see cref="None.Value"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Some<None> Ok()
    {
        return new(None.Value);
    }

    /// <summary>
    /// A problem of type <c>Error</c> with <paramref name="detail"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Problem Er(string detail)
    {
        return Problem.New("Error", detail: detail);
    }

    /// <summary>
    /// The problem of <paramref name="exception"/>; a <see cref="ProblemException"/>'s problem as is.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Problem Er(Exception exception)
    {
        return Problem.New(exception);
    }

    /// <summary>
    /// The value <paramref name="factory"/> returns, or the problem of what it throws.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T> From<TState, T>(TState state, Func<TState, T> factory) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(factory);
        try
        {
            var v = factory(state);
            return Ok(v);
        }
        catch (Exception ex)
        {
            return Er(ex);
        }
    }

    /// <summary>
    /// The value <paramref name="factory"/> returns, or the problem of what it throws.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T> From<T>(Func<T> factory) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(factory);
        return From(factory, static factory => factory());
    }

    /// <summary>
    /// An ok result of <paramref name="value"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T> From<T>(T value) where T : notnull
    {
        return value;
    }

    /// <summary>
    /// The value of the task <paramref name="task"/> returns, or the problem of what it throws.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [OverloadResolutionPriority(1)]
    public static async Task<Result<T>> From<TState, T>(TState state, Func<TState, Task<T>> task) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(task);
        try
        {
            var v = await task(state);
            return Ok(v);
        }
        catch (Exception ex)
        {
            return Er(ex);
        }
    }

    /// <summary>
    /// The value of the task <paramref name="task"/> returns, or the problem of what it throws.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [OverloadResolutionPriority(1)]
    public static Task<Result<T>> From<T>(Func<Task<T>> task) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(task);
        return From(task, static task => task());
    }

    /// <summary>
    /// The value of <paramref name="task"/>, or the problem of what it throws.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Task<Result<T>> From<T>(Task<T> task) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(task);
        return From(task, static task => task);
    }

    /// <summary>
    /// The value of the task <paramref name="valueTask"/> returns, or the problem of what it throws.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static async ValueTask<Result<T>> From<TState, T>(TState state, Func<TState, ValueTask<T>> valueTask) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(valueTask);
        try
        {
            var v = await valueTask(state);
            return Ok(v);
        }
        catch (Exception ex)
        {
            return Er(ex);
        }
    }

    /// <summary>
    /// The value of the task <paramref name="valueTask"/> returns, or the problem of what it throws.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValueTask<Result<T>> From<T>(Func<ValueTask<T>> valueTask) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(valueTask);
        return From(valueTask, static valueTask => valueTask());
    }

    /// <summary>
    /// The value of <paramref name="valueTask"/>, or the problem of what it throws.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValueTask<Result<T>> From<T>(ValueTask<T> valueTask) where T : notnull
    {
        return From(valueTask, static valueTask => valueTask);
    }

    /// <param name="task">The task.</param>
    extension<T>(Task<T> task) where T : notnull
    {
        /// <summary>
        /// The task's value, or the problem of what it throws.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Task<Result<T>> ToResult()
        {
            return From(task);
        }
    }

    /// <param name="task">The task.</param>
    extension<T>(ValueTask<T> task) where T : notnull
    {
        /// <summary>
        /// The task's value, or the problem of what it throws.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ValueTask<Result<T>> ToResult()
        {
            return From(task);
        }
    }

    /// <param name="result">The result.</param>
    extension<TState, TTo, T>(Result<T> result)
        where TTo : notnull
        where T : notnull
    {
        /// <summary>
        /// When ok, the value <paramref name="factory"/> returns for it, or the problem of what it throws;
        /// otherwise the result's problem.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TTo> Then(TState state, Func<TState, T, TTo> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);
            try
            {
                return result.IsOk(out var value, out var problem) ? factory(state, value) : problem;
            }
            catch (Exception ex)
            {
                return Er(ex);
            }
        }

        /// <summary>
        /// When ok, the value of the task <paramref name="task"/> returns for it, or the problem of what it
        /// throws; otherwise the result's problem.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [OverloadResolutionPriority(1)]
        public async Task<Result<TTo>> Then(TState state, Func<TState, T, CancellationToken, Task<TTo>> task, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(task);
            try
            {
                return result.IsOk(out var value, out var problem) ? await task(state, value, ct) : problem;
            }
            catch (Exception ex)
            {
                return Er(ex);
            }
        }

        /// <summary>
        /// When ok, the value of the task <paramref name="valueTask"/> returns for it, or the problem of what it
        /// throws; otherwise the result's problem.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public async ValueTask<Result<TTo>> Then(TState state, Func<TState, T, CancellationToken, ValueTask<TTo>> valueTask, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(valueTask);
            try
            {
                return result.IsOk(out var value, out var problem) ? await valueTask(state, value, ct) : problem;
            }
            catch (Exception ex)
            {
                return Er(ex);
            }
        }

        /// <summary>
        /// When ok, the result <paramref name="factory"/> returns for it, or the problem of what it throws;
        /// otherwise the result's problem.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TTo> Then(TState state, Func<TState, T, Result<TTo>> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);
            try
            {
                return result.IsOk(out var value, out var problem) ? factory(state, value) : problem;
            }
            catch (Exception ex)
            {
                return Er(ex);
            }
        }

        /// <summary>
        /// When ok, the result of the task <paramref name="task"/> returns for it, or the problem of what it
        /// throws; otherwise the result's problem.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [OverloadResolutionPriority(1)]
        public async Task<Result<TTo>> Then(TState state, Func<TState, T, CancellationToken, Task<Result<TTo>>> task, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(task);
            try
            {
                return result.IsOk(out var value, out var problem) ? await task(state, value, ct) : problem;
            }
            catch (Exception ex)
            {
                return Er(ex);
            }
        }

        /// <summary>
        /// When ok, the result of the task <paramref name="valueTask"/> returns for it, or the problem of what it
        /// throws; otherwise the result's problem.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public async ValueTask<Result<TTo>> Then(TState state, Func<TState, T, CancellationToken, ValueTask<Result<TTo>>> valueTask, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(valueTask);
            try
            {
                return result.IsOk(out var value, out var problem) ? await valueTask(state, value, ct) : problem;
            }
            catch (Exception ex)
            {
                return Er(ex);
            }
        }
    }

    /// <param name="result">The result.</param>
    extension<TTo, T>(Result<T> result)
        where TTo : notnull
        where T : notnull
    {
        /// <inheritdoc cref="Then{TState, TTo, T}(Result{T}, TState, Func{TState, T, TTo})"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TTo> Then(Func<T, TTo> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);
            return Then(result, factory, static (func, x) => func(x));
        }

        /// <inheritdoc cref="Then{TState, TTo, T}(Result{T}, TState, Func{TState, T, CancellationToken, Task{TTo}}, CancellationToken)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [OverloadResolutionPriority(1)]
        public Task<Result<TTo>> Then(Func<T, CancellationToken, Task<TTo>> task, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(task);
            return Then(result, task, static (func, x, ct) => func(x, ct), ct);
        }

        /// <inheritdoc cref="Then{TState, TTo, T}(Result{T}, TState, Func{TState, T, CancellationToken, ValueTask{TTo}}, CancellationToken)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ValueTask<Result<TTo>> Then(Func<T, CancellationToken, ValueTask<TTo>> valueTask, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(valueTask);
            return Then(result, valueTask, static (func, x, ct) => func(x, ct), ct);
        }

        /// <inheritdoc cref="Then{TState, TTo, T}(Result{T}, TState, Func{TState, T, Result{TTo}})"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TTo> Then(Func<T, Result<TTo>> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);
            return Then(result, factory, static (func, x) => func(x));
        }

        /// <inheritdoc cref="Then{TState, TTo, T}(Result{T}, TState, Func{TState, T, CancellationToken, Task{Result{TTo}}}, CancellationToken)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [OverloadResolutionPriority(1)]
        public Task<Result<TTo>> Then(Func<T, CancellationToken, Task<Result<TTo>>> task, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(task);
            return Then(result, task, static (func, x, ct) => func(x, ct), ct);
        }

        /// <inheritdoc cref="Then{TState, TTo, T}(Result{T}, TState, Func{TState, T, CancellationToken, ValueTask{Result{TTo}}}, CancellationToken)"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ValueTask<Result<TTo>> Then(Func<T, CancellationToken, ValueTask<Result<TTo>>> valueTask, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(valueTask);
            return Then(result, valueTask, static (func, x, ct) => func(x, ct), ct);
        }

        /// <summary>
        /// The value <paramref name="ok"/> returns for the ok value, or <paramref name="er"/> for the problem.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TTo Match(Func<T, TTo> ok, Func<Problem, TTo> er)
        {
            ArgumentNullException.ThrowIfNull(ok);
            ArgumentNullException.ThrowIfNull(er);
            return result.IsOk(out var value, out var problem) ? ok(value) : er(problem);
        }
    }

}
