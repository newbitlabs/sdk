using System.Text.Json;
using NewBitLabs.Primitives.Abstract;
using NewBitLabs.Primitives.Common;

namespace NewBitLabs.Primitives.Test;

/// <summary>
/// <see cref="Result{T}"/> and <see cref="Result"/>: cases, conversions, checks, equality, creating and chaining, and JSON.
/// </summary>
public sealed class ResultTests
{
    [Test]
    public async Task An_ok_result_rejects_a_null_value()
    {
        await Assert.That(() => (Result<string>)(string)null!).Throws<ArgumentNullException>();
        await Assert.That(() => (Result<string>)default(Some<string>)).Throws<ArgumentNullException>();
        await Assert.That(Result.From(() => (string)null!).IsEr(out var problem) && problem.Type == typeof(ArgumentNullException).ToString()).IsTrue();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Switch_matches_the_case(bool isOk)
    {
        Result<int> result = isOk ? 3 : Problem.New("NotFound");

        var text = result switch
        {
            Some<int> ok => $"ok {ok.Value}",
            Problem er => $"er {er.Type}",
        };

        await Assert.That(text).IsEqualTo(isOk ? "ok 3" : "er NotFound");
    }

    [Test]
    public async Task Default_is_the_uninitialized_problem()
    {
        Result<int> result = default;

        await Assert.That(result.IsEr(out var problem)).IsTrue();
        await Assert.That(problem).IsSameReferenceAs(Problem.Uninitialized);
        await Assert.That(result is Problem).IsTrue();
    }

    [Test]
    public async Task Converts_from_a_value_an_ok_a_problem_and_an_exception()
    {
        Result<int> value = 3;
        Result<int> ok = new Some<int>(4);
        Result<int> problem = Problem.New("NotFound");
        Result<int> exception = new InvalidOperationException("broken");

        await Assert.That(value.IsOk(out var v) && v == 3).IsTrue();
        await Assert.That(ok.IsOk(out var o) && o == 4).IsTrue();
        await Assert.That(problem.IsEr(out var p) && p.Type == "NotFound").IsTrue();
        await Assert.That(exception.IsEr(out var e) && e.Type == typeof(InvalidOperationException).FullName).IsTrue();
    }

    [Test]
    public async Task Constructing_from_a_null_problem_throws()
    {
        await Assert.That(() => new Result<int>((Problem)null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task IsOk_and_IsEr_on_an_ok_result()
    {
        Result<string> result = "value";

        await Assert.That(result.IsOk()).IsTrue();
        await Assert.That(result.IsEr()).IsFalse();
        await Assert.That(result.IsOk(out var value, out var problem)).IsTrue();
        await Assert.That(value).IsEqualTo("value");
        await Assert.That(problem).IsNull();
        await Assert.That(result.IsEr(out problem, out value)).IsFalse();
        await Assert.That(value).IsEqualTo("value");
        await Assert.That(problem).IsNull();
    }

    [Test]
    public async Task IsOk_and_IsEr_on_a_problem()
    {
        var notFound = Problem.New("NotFound");
        Result<string> result = notFound;

        await Assert.That(result.IsOk()).IsFalse();
        await Assert.That(result.IsEr()).IsTrue();
        await Assert.That(result.IsOk(out var value, out var problem)).IsFalse();
        await Assert.That(value).IsNull();
        await Assert.That(problem).IsSameReferenceAs(notFound);
        await Assert.That(result.IsEr(out problem, out value)).IsTrue();
        await Assert.That(value).IsNull();
        await Assert.That(problem).IsSameReferenceAs(notFound);
    }

    [Test]
    public async Task Deconstruct_sets_one_of_the_two()
    {
        var (value, problem) = (Result<string>)"value";
        var (noValue, notFound) = (Result<string>)Problem.New("NotFound");

        await Assert.That(value).IsEqualTo("value");
        await Assert.That(problem).IsNull();
        await Assert.That(noValue).IsNull();
        await Assert.That(notFound!.Type).IsEqualTo("NotFound");
    }

    [Test]
    public async Task Equal_when_both_ok_with_equal_values_or_both_problems_of_one_type()
    {
        Result<int> three = 3;
        Result<int> otherThree = 3;
        Result<int> four = 4;
        Result<int> notFound = Problem.New("NotFound", 404);
        Result<int> otherNotFound = Problem.New("NotFound", 410, detail: "gone");
        Result<int> conflict = Problem.New("Conflict");

        await Assert.That(three == otherThree).IsTrue();
        await Assert.That(three.GetHashCode()).IsEqualTo(otherThree.GetHashCode());
        await Assert.That(three != four).IsTrue();
        await Assert.That(notFound == otherNotFound).IsTrue();
        await Assert.That(notFound.GetHashCode()).IsEqualTo(otherNotFound.GetHashCode());
        await Assert.That(notFound != conflict).IsTrue();
        await Assert.That(three.Equals((object)otherThree)).IsTrue();
        await Assert.That(three.Equals((object)3)).IsFalse();
    }

    [Test]
    public async Task Equals_a_value_or_a_problem()
    {
        Result<string> ok = "value";
        Result<string> notFound = Problem.New("NotFound");

        await Assert.That(ok.Equals("value")).IsTrue();
        await Assert.That(ok.Equals((string?)null)).IsFalse();
        await Assert.That(ok.Equals(Problem.New("NotFound"))).IsFalse();
        await Assert.That(notFound.Equals(Problem.New("NotFound"))).IsTrue();
        await Assert.That(notFound.Equals("value")).IsFalse();
    }

    [Test]
    public async Task ToString_is_the_value_or_the_problem()
    {
        Result<int> ok = 3;
        Result<int> problem = Problem.New("NotFound", 404);

        await Assert.That(ok.ToString()).IsEqualTo("3");
        await Assert.That(problem.ToString()).IsEqualTo("NotFound (404)");
    }

    [Test]
    public async Task CreateEr_creates_a_problem_result_generically()
    {
        var result = Fail<Result<int>>(Problem.New("NotFound"));

        await Assert.That(result.IsEr(out var problem) && problem.Type == "NotFound").IsTrue();

        static TResult Fail<TResult>(Problem problem) where TResult : IResultUnion<TResult> => TResult.CreateEr(problem);
    }

    private static readonly string invalidOperation = typeof(InvalidOperationException).FullName!;

    [Test]
    public async Task Ok_creates_the_ok_case()
    {
        Result<int> value = 2;
        var ok = Result.Ok(3);
        var none = Result.Ok();
        Result<int> then = value.Then(x => Result.Ok(x + 1));

        await Assert.That(ok).IsEqualTo(3);
        await Assert.That(none).IsEqualTo(None.Value);
        await Assert.That(then).IsEqualTo(3);
        await Assert.That(() => Result.Ok<string>(null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task From_returns_the_value_or_the_problem_of_what_is_thrown()
    {
        await Assert.That(Result.From(() => 3)).IsEqualTo(3);
        await Assert.That(Result.From(2, static state => state + 1)).IsEqualTo(3);
        await Assert.That(Result.From(Throw).IsEr(out var problem)).IsTrue();
        await Assert.That(problem!.Type).IsEqualTo(invalidOperation);
    }

    [Test]
    public async Task From_a_delegate_returning_nothing_returns_none_or_the_problem_of_what_it_throws()
    {
        var calls = new List<int>();

        Result<None>[] ok =
        [
            Result.From(Add),
            Result.From(() => calls.Add(2)),
            Result.From(() => { calls.Add(3); }),
            Result.From(calls, static calls => calls.Add(4)),
        ];
        Result<None> failed = Result.From(() => Fail("broken"));
        Result<None> failedWithState = Result.From("broken", static message => Fail(message));

        await Assert.That(ok.All(result => result.IsOk())).IsTrue();
        await Assert.That(string.Join(",", calls)).IsEqualTo("1,2,3,4");
        await Assert.That(failed.IsEr(out var problem) && problem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That(failedWithState.IsEr(out problem) && problem.Detail == "broken").IsTrue();
        await Assert.That(() => { _ = Result.From((Action)null!); }).Throws<ArgumentNullException>();
        await Assert.That(() => { _ = Result.From(0, (Action<int>)null!); }).Throws<ArgumentNullException>();

        void Add() => calls.Add(1);
        static void Fail(string message) => throw new InvalidOperationException(message);
    }

    [Test]
    public async Task Then_with_a_step_returning_nothing_returns_none_or_the_problem()
    {
        var calls = new List<int>();
        var notFound = Problem.New("NotFound");
        Result<int> result = 1;
        Result<int> missing = notFound;
        var task = Task.FromResult(result);
        var valueTask = ValueTask.FromResult(result);

        Result<None> none = result.Then(calls.Add);
        Result<None> noneState = result.Then(calls, static (calls, x) => calls.Add(x + 1));
        Result<None> taskNone = await task.Then(x => calls.Add(x + 2));
        Result<None> taskNoneState = await task.Then(calls, static (calls, x) => calls.Add(x + 3));
        Result<None> valueTaskNone = await valueTask.Then(x => calls.Add(x + 4));
        Result<None> valueTaskNoneState = await valueTask.Then(calls, static (calls, x) => calls.Add(x + 5));
        Result<None> skipped = missing.Then(calls.Add);
        Result<None> failed = result.Then(Fail);
        Result<None> taskFailed = await task.Then(Fail);
        Result<None> valueTaskFailed = await valueTask.Then(Fail);

        foreach (var ok in new[] { none, noneState, taskNone, taskNoneState, valueTaskNone, valueTaskNoneState })
            await Assert.That(ok.IsOk()).IsTrue();
        await Assert.That(string.Join(",", calls)).IsEqualTo("1,2,3,4,5,6");
        await Assert.That(skipped.IsEr(out var problem) && ReferenceEquals(problem, notFound)).IsTrue();
        foreach (var er in new[] { failed, taskFailed, valueTaskFailed })
            await Assert.That(er.IsEr(out problem) && problem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That(() => { _ = result.Then((Action<int>)null!); }).Throws<ArgumentNullException>();
        await Assert.That(() => { _ = task.Then((Action<int>)null!); }).Throws<ArgumentNullException>();
        await Assert.That(() => { _ = valueTask.Then(0, (Action<int, int>)null!); }).Throws<ArgumentNullException>();

        static void Fail(int x) => throw new InvalidOperationException();
    }

    [Test]
    public async Task From_a_task_returns_its_value_or_the_problem_of_what_it_throws()
    {
        await Assert.That(await Result.From(() => Task.FromResult(3))).IsEqualTo(3);
        await Assert.That(await Task.FromResult(3).ToResult()).IsEqualTo(3);
        await Assert.That(await Result.From(2, static state => Task.FromResult(state + 1))).IsEqualTo(3);
        await Assert.That((await Task.FromException<int>(new InvalidOperationException()).ToResult()).IsEr()).IsTrue();
        await Assert.That((await Result.From(ThrowAsync)).IsEr()).IsTrue();
    }

    [Test]
    public async Task From_a_value_task_returns_its_value_or_the_problem_of_what_it_throws()
    {
        await Assert.That(await Result.From(() => ValueTask.FromResult(3))).IsEqualTo(3);
        await Assert.That(await ValueTask.FromResult(3).ToResult()).IsEqualTo(3);
        await Assert.That(await Result.From(2, static state => ValueTask.FromResult(state + 1))).IsEqualTo(3);
        await Assert.That((await ValueTask.FromException<int>(new InvalidOperationException()).ToResult()).IsEr()).IsTrue();
    }

    [Test]
    public async Task ToResult_on_a_task_without_a_value_returns_none_or_the_problem_of_what_it_throws()
    {
        Result<None> task = await Task.CompletedTask.ToResult();
        Result<None> valueTask = await ValueTask.CompletedTask.ToResult();
        Result<None> failedTask = await Task.FromException(new InvalidOperationException()).ToResult();
        Result<None> failedValueTask = await ValueTask.FromException(new InvalidOperationException()).ToResult();

        await Assert.That(task.IsOk()).IsTrue();
        await Assert.That(valueTask.IsOk()).IsTrue();
        await Assert.That(failedTask.IsEr(out var problem) && problem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That(failedValueTask.IsEr(out problem) && problem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That(async () => await ((Task)null!).ToResult()).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task From_a_task_without_a_value_returns_none_or_the_problem_of_what_it_throws()
    {
        Task<Result<None>>[] ok =
        [
            Result.From(Done),
            Task.CompletedTask.ToResult(),
            Result.From(async () => { await Task.Yield(); }),
            Result.From(2, static _ => Task.CompletedTask),
            Result.From(2, static async _ => { await Task.Yield(); }),
        ];
        Task<Result<None>>[] failed =
        [
            Result.From(ThrowBeforeTheTask),
            Task.FromException(new InvalidOperationException()).ToResult(),
            Result.From(async () => { await Task.Yield(); throw new InvalidOperationException(); }),
        ];

        foreach (var result in ok)
            await Assert.That((await result).IsOk()).IsTrue();
        foreach (var result in failed)
            await Assert.That((await result).IsEr(out var problem) && problem.Is<InvalidOperationException>()).IsTrue();

        static Task Done() => Task.CompletedTask;
        static Task ThrowBeforeTheTask() => throw new InvalidOperationException();
    }

    [Test]
    public async Task From_a_value_task_without_a_value_returns_none_or_the_problem_of_what_it_throws()
    {
        ValueTask<Result<None>> method = Result.From(Done);
        ValueTask<Result<None>> valueTask = ValueTask.CompletedTask.ToResult();
        ValueTask<Result<None>> lambda = Result.From(valueTask: async () => { await Task.Yield(); });
        ValueTask<Result<None>> withState = Result.From(2, static _ => ValueTask.CompletedTask);
        ValueTask<Result<None>> failed = Result.From(ThrowBeforeTheTask);
        ValueTask<Result<None>> faulted = ValueTask.FromException(new InvalidOperationException()).ToResult();

        await Assert.That((await method).IsOk()).IsTrue();
        await Assert.That((await valueTask).IsOk()).IsTrue();
        await Assert.That((await lambda).IsOk()).IsTrue();
        await Assert.That((await withState).IsOk()).IsTrue();
        await Assert.That((await failed).IsEr(out var problem) && problem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That((await faulted).IsEr(out problem) && problem.Is<InvalidOperationException>()).IsTrue();

        static ValueTask Done() => ValueTask.CompletedTask;
        static ValueTask ThrowBeforeTheTask() => throw new InvalidOperationException();
    }

    [Test]
    public async Task An_async_lambda_picks_the_task_overload_unless_named_valueTask()
    {
        Result<int> result = 3;

        Task<Result<int>> from = Result.From(async () => { await Task.Yield(); return 3; });
        Task<Result<int>> fromThrowing = Result.From<int>(() => throw new InvalidOperationException());
        ValueTask<Result<int>> fromValueTask = Result.From(valueTask: async () => { await Task.Yield(); return 3; });
        ValueTask<Result<int>> fromValueTaskWithState = Result.From(2, valueTask: static async state => { await Task.Yield(); return state + 1; });
        Task<Result<int>> then = result.Then(async x => { await Task.Yield(); return x * 2; });
        ValueTask<Result<int>> thenValueTask = result.Then(valueTask: async x => { await Task.Yield(); return x * 2; });
        ValueTask<Result<int>> thenValueTaskWithState = result.Then(10, valueTask: static async (state, x) => { await Task.Yield(); return state + x; });

        await Assert.That(await from).IsEqualTo(3);
        await Assert.That((await fromThrowing).IsEr()).IsTrue();
        await Assert.That(await fromValueTask).IsEqualTo(3);
        await Assert.That(await fromValueTaskWithState).IsEqualTo(3);
        await Assert.That(await then).IsEqualTo(6);
        await Assert.That(await thenValueTask).IsEqualTo(6);
        await Assert.That(await thenValueTaskWithState).IsEqualTo(13);
    }

    [Test]
    public async Task A_method_picks_the_overload_of_its_task_type()
    {
        Result<int> result = 3;

        Task<Result<int>> from = Result.From(GetTask);
        ValueTask<Result<int>> fromValueTask = Result.From(GetValueTask);
        Task<Result<int>> then = result.Then(TwiceTask);
        ValueTask<Result<int>> thenValueTask = result.Then(TwiceValueTask);

        await Assert.That(await from).IsEqualTo(3);
        await Assert.That(await fromValueTask).IsEqualTo(3);
        await Assert.That(await then).IsEqualTo(6);
        await Assert.That(await thenValueTask).IsEqualTo(6);

        static Task<int> GetTask() => Task.FromResult(3);
        static ValueTask<int> GetValueTask() => ValueTask.FromResult(3);
        static Task<int> TwiceTask(int x) => Task.FromResult(x * 2);
        static ValueTask<int> TwiceValueTask(int x) => ValueTask.FromResult(x * 2);
    }

    private static int Throw() => throw new InvalidOperationException();

    private static Task<int> ThrowAsync() => throw new InvalidOperationException();

    [Test]
    public async Task Then_maps_an_ok_value()
    {
        Result<int> result = 3;

        await Assert.That(result.Then(x => x * 2)).IsEqualTo(6);
        await Assert.That(result.Then(10, static (state, x) => state + x)).IsEqualTo(13);
    }

    [Test]
    public async Task Then_binds_a_result()
    {
        Result<int> result = 3;

        Result<int> ok = result.Then(x => (Result<int>)(x * 2));
        Result<int> problem = result.Then(x => x > 1 ? (Result<int>)Problem.New("TooBig") : x);

        await Assert.That(ok).IsEqualTo(6);
        await Assert.That(problem.IsEr(out var tooBig) && tooBig.Type == "TooBig").IsTrue();
    }

    [Test]
    public async Task Then_keeps_the_problem_without_calling_the_factory()
    {
        var notFound = Problem.New("NotFound");
        Result<int> result = notFound;
        var called = false;

        var mapped = result.Then(x => { called = true; return x * 2; });
        var awaited = await result.Then(x => { called = true; return Task.FromResult(x); });

        await Assert.That(called).IsFalse();
        await Assert.That(mapped.IsEr(out var problem)).IsTrue();
        await Assert.That(problem).IsSameReferenceAs(notFound);
        await Assert.That(awaited.IsEr(out problem)).IsTrue();
        await Assert.That(problem).IsSameReferenceAs(notFound);
    }

    [Test]
    public async Task Then_turns_what_is_thrown_into_its_problem()
    {
        Result<int> result = 3;

        var mapped = result.Then(int (_) => throw new InvalidOperationException());
        var bound = result.Then<int, int>(Result<int> (_) => throw new InvalidOperationException());
        var awaited = await result.Then(_ => Task.FromException<int>(new InvalidOperationException()));
        var valueAwaited = await result.Then(_ => ValueTask.FromException<int>(new InvalidOperationException()));

        await Assert.That(mapped.IsEr(out var problem) && problem.Type == invalidOperation).IsTrue();
        await Assert.That(bound.IsEr(out problem) && problem.Type == invalidOperation).IsTrue();
        await Assert.That(awaited.IsEr(out problem) && problem.Type == invalidOperation).IsTrue();
        await Assert.That(valueAwaited.IsEr(out problem) && problem.Type == invalidOperation).IsTrue();
    }

    [Test]
    public async Task A_thrown_ProblemException_gives_its_problem()
    {
        var notFound = Problem.New("NotFound", 404);
        Result<int> result = 3;

        Result<int> converted = new ProblemException(notFound);
        var from = Result.From(notFound, ThrowProblem);
        var fromTask = await Task.FromException<int>(new ProblemException(notFound)).ToResult();
        var then = result.Then(int (_) => throw new ProblemException(notFound));
        var thenTask = await result.Then(_ => Task.FromException<int>(new ProblemException(notFound)));
        var thenValueTask = await result.Then(_ => ValueTask.FromException<int>(new ProblemException(notFound)));

        foreach (var problemResult in new[] { converted, from, fromTask, then, thenTask, thenValueTask })
        {
            await Assert.That(problemResult.IsEr(out var problem) && ReferenceEquals(problem, notFound)).IsTrue();
        }

        static int ThrowProblem(Problem problem) => throw new ProblemException(problem);
    }

    [Test]
    public async Task An_async_Then_returning_a_result_flattens_it()
    {
        Result<int> result = 3;
        Result<int> missing = Problem.New("Missing");
        var notFound = Problem.New("NotFound");

        Task<Result<int>> task = result.Then(x => Task.FromResult<Result<int>>(x * 2));
        Task<Result<int>> taskProblem = result.Then(_ => Task.FromResult<Result<int>>(notFound));
        ValueTask<Result<int>> valueTask = result.Then(x => ValueTask.FromResult<Result<int>>(x * 2));
        Task<Result<int>> withState = result.Then(10, static (state, x) => Task.FromResult<Result<int>>(state + x));
        ValueTask<Result<int>> valueTaskWithState = result.Then(10, static (state, x) => ValueTask.FromResult<Result<int>>(state + x));
        Task<Result<int>> asyncLambda = result.Then(async x => { await Task.Yield(); return x > 1 ? (Result<int>)notFound : x; });
        ValueTask<Result<int>> namedValueTask = result.Then(valueTask: async x => { await Task.Yield(); return (Result<int>)(x * 2); });
        Task<Result<int>> method = result.Then(FindAsync);
        ValueTask<Result<int>> valueTaskMethod = result.Then(FindValueTaskAsync);
        Task<Result<int>> skipped = missing.Then(FindAsync);

        await Assert.That(await task).IsEqualTo(6);
        await Assert.That(await taskProblem).IsEqualTo(notFound);
        await Assert.That(await valueTask).IsEqualTo(6);
        await Assert.That(await withState).IsEqualTo(13);
        await Assert.That(await valueTaskWithState).IsEqualTo(13);
        await Assert.That(await asyncLambda).IsEqualTo(notFound);
        await Assert.That(await namedValueTask).IsEqualTo(6);
        await Assert.That(await method).IsEqualTo(notFound);
        await Assert.That(await valueTaskMethod).IsEqualTo(notFound);
        await Assert.That(await skipped).IsEqualTo(Problem.New("Missing"));

        static Task<Result<int>> FindAsync(int x) => Task.FromResult<Result<int>>(Problem.New("NotFound"));
        static ValueTask<Result<int>> FindValueTaskAsync(int x) => ValueTask.FromResult<Result<int>>(Problem.New("NotFound"));
    }

    [Test]
    public async Task An_async_Then_returning_a_result_turns_what_it_throws_into_a_problem()
    {
        Result<int> result = 3;

        var awaited = await result.Then(_ => Task.FromException<Result<int>>(new InvalidOperationException()));
        var valueAwaited = await result.Then(_ => ValueTask.FromException<Result<int>>(new InvalidOperationException()));

        await Assert.That(awaited.IsEr(out var problem) && problem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That(valueAwaited.IsEr(out var valueProblem) && valueProblem.Is<InvalidOperationException>()).IsTrue();
    }

    [Test]
    public async Task A_null_delegate_throws_instead_of_becoming_a_problem()
    {
        Result<int> result = 3;

        await Assert.That(() => Result.From<int>((Func<int>)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ((Task<int>)null!).ToResult()).Throws<ArgumentNullException>();
        await Assert.That(() => Result.From<int>((Func<Task<int>>)null!)).Throws<ArgumentNullException>();
        await Assert.That(async () => await Result.From<int>((Func<ValueTask<int>>)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => result.Then((Func<int, int>)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => result.Then((Func<int, Result<int>>)null!)).Throws<ArgumentNullException>();
        await Assert.That(async () => await result.Then(0, (Func<int, int, Task<int>>)null!)).Throws<ArgumentNullException>();
        await Assert.That(async () => await result.Then(0, (Func<int, int, ValueTask<Result<int>>>)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => result.Match(null!, _ => 0)).Throws<ArgumentNullException>();
        await Assert.That(() => result.Match(x => x, null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task Then_on_a_task_of_a_result_chains_every_kind_of_step()
    {
        Task<Result<int>> chain = Task.FromResult(3).ToResult()
            .Then(x => x + 1)
            .Then(x => (Result<int>)(x + 1))
            .Then(x => Task.FromResult(x + 1))
            .Then(x => Task.FromResult<Result<int>>(x + 1))
            .Then(async x => { await Task.Yield(); return x + 1; })
            .Then(10, static (state, x) => state + x)
            .Then(10, static (state, x) => (Result<int>)(state + x))
            .Then(10, static (state, x) => Task.FromResult(state + x))
            .Then(10, static (state, x) => Task.FromResult<Result<int>>(state + x));

        await Assert.That(await chain).IsEqualTo(48);
    }

    [Test]
    public async Task Then_on_a_task_of_a_result_keeps_the_first_problem_and_catches_what_is_thrown()
    {
        var notFound = Problem.New("NotFound");
        var called = false;

        var skipped = await Task.FromResult<Result<int>>(notFound)
            .Then(x => { called = true; return x; })
            .Then(x => { called = true; return Task.FromResult(x); });
        var faulted = await Task.FromException<Result<int>>(new InvalidOperationException()).Then(x => x);
        var thrown = await Task.FromResult<Result<int>>(3).Then(_ => Task.FromException<int>(new InvalidOperationException()));

        await Assert.That(called).IsFalse();
        await Assert.That(skipped.IsEr(out var problem) && ReferenceEquals(problem, notFound)).IsTrue();
        await Assert.That(faulted.IsEr(out problem) && problem.Type == invalidOperation).IsTrue();
        await Assert.That(thrown.IsEr(out problem) && problem.Type == invalidOperation).IsTrue();
    }

    [Test]
    public async Task Then_on_a_value_task_of_a_result_chains_every_kind_of_step()
    {
        ValueTask<Result<int>> chain = ValueTask.FromResult(3).ToResult()
            .Then(x => x + 1)
            .Then(x => (Result<int>)(x + 1))
            .Then(x => ValueTask.FromResult(x + 1))
            .Then(x => ValueTask.FromResult<Result<int>>(x + 1))
            .Then(async x => { await Task.Yield(); return x + 1; })
            .Then(10, static (state, x) => state + x)
            .Then(10, static (state, x) => (Result<int>)(state + x))
            .Then(10, static (state, x) => ValueTask.FromResult(state + x))
            .Then(10, static (state, x) => ValueTask.FromResult<Result<int>>(state + x));

        await Assert.That(await chain).IsEqualTo(48);
    }

    [Test]
    public async Task Then_on_a_value_task_of_a_result_keeps_the_first_problem_and_catches_what_is_thrown()
    {
        var notFound = Problem.New("NotFound");
        var called = false;

        var skipped = await ValueTask.FromResult<Result<int>>(notFound)
            .Then(x => { called = true; return x; })
            .Then(x => { called = true; return ValueTask.FromResult(x); });
        var faulted = await ValueTask.FromException<Result<int>>(new InvalidOperationException()).Then(x => x);
        var thrown = await ValueTask.FromResult<Result<int>>(3).Then(_ => ValueTask.FromException<int>(new InvalidOperationException()));

        await Assert.That(called).IsFalse();
        await Assert.That(skipped.IsEr(out var problem) && ReferenceEquals(problem, notFound)).IsTrue();
        await Assert.That(faulted.IsEr(out problem) && problem.Type == invalidOperation).IsTrue();
        await Assert.That(thrown.IsEr(out problem) && problem.Type == invalidOperation).IsTrue();
    }

    [Test]
    public async Task Then_on_a_result_awaits_a_step_without_a_token()
    {
        Result<int> source = 3;

        Task<Result<int>> tValue = source.Then(x => Task.FromResult(x + 1));
        Task<Result<int>> tResult = source.Then(x => Task.FromResult<Result<int>>(x + 1));
        Task<Result<None>> tNone = source.Then(_ => Task.CompletedTask);
        Task<Result<int>> tValueState = source.Then(1, static (state, x) => Task.FromResult(state + x));
        Task<Result<int>> tResultState = source.Then(1, static (state, x) => Task.FromResult<Result<int>>(state + x));
        Task<Result<None>> tNoneState = source.Then(1, static (_, _) => Task.CompletedTask);
        Task<Result<None>> tFailed = source.Then(FailTask);
        Task<Result<int>> tProblem = source.Then(FindTask);

        ValueTask<Result<int>> vValue = source.Then(x => ValueTask.FromResult(x + 1));
        ValueTask<Result<int>> vResult = source.Then(x => ValueTask.FromResult<Result<int>>(x + 1));
        ValueTask<Result<None>> vNone = source.Then(_ => ValueTask.CompletedTask);
        ValueTask<Result<int>> vValueState = source.Then(1, static (state, x) => ValueTask.FromResult(state + x));
        ValueTask<Result<int>> vResultState = source.Then(1, static (state, x) => ValueTask.FromResult<Result<int>>(state + x));
        ValueTask<Result<None>> vNoneState = source.Then(1, static (_, _) => ValueTask.CompletedTask);
        ValueTask<Result<None>> vFailed = source.Then(FailValueTask);
        ValueTask<Result<int>> vProblem = source.Then(FindValueTask);

        Task<Result<int>> lambda = source.Then(async x => { await Task.Yield(); return x + 1; });
        Task<Result<None>> noneLambda = source.Then(async _ => { await Task.Yield(); });

        await Assert.That(await tValue).IsEqualTo(4);
        await Assert.That(await tResult).IsEqualTo(4);
        await Assert.That(await tValueState).IsEqualTo(4);
        await Assert.That(await tResultState).IsEqualTo(4);
        await Assert.That(await vValue).IsEqualTo(4);
        await Assert.That(await vResult).IsEqualTo(4);
        await Assert.That(await vValueState).IsEqualTo(4);
        await Assert.That(await vResultState).IsEqualTo(4);
        await Assert.That(await lambda).IsEqualTo(4);
        await Assert.That((await tNone).IsOk()).IsTrue();
        await Assert.That((await tNoneState).IsOk()).IsTrue();
        await Assert.That((await vNone).IsOk()).IsTrue();
        await Assert.That((await vNoneState).IsOk()).IsTrue();
        await Assert.That((await noneLambda).IsOk()).IsTrue();
        await Assert.That((await tFailed).IsEr(out var tFailedProblem) && tFailedProblem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That((await vFailed).IsEr(out var vFailedProblem) && vFailedProblem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That((await tProblem).IsEr(out var tProblemFound) && tProblemFound.Type == "NotFound").IsTrue();
        await Assert.That((await vProblem).IsEr(out var vProblemFound) && vProblemFound.Type == "NotFound").IsTrue();
    }

    [Test]
    public async Task Then_on_a_task_of_a_result_awaits_a_step_without_a_token()
    {
        Task<Result<int>> tValue = Task.FromResult<Result<int>>(3).Then(x => Task.FromResult(x + 1));
        Task<Result<int>> tResult = Task.FromResult<Result<int>>(3).Then(x => Task.FromResult<Result<int>>(x + 1));
        Task<Result<None>> tNone = Task.FromResult<Result<int>>(3).Then(_ => Task.CompletedTask);
        Task<Result<int>> tValueState = Task.FromResult<Result<int>>(3).Then(1, static (state, x) => Task.FromResult(state + x));
        Task<Result<int>> tResultState = Task.FromResult<Result<int>>(3).Then(1, static (state, x) => Task.FromResult<Result<int>>(state + x));
        Task<Result<None>> tNoneState = Task.FromResult<Result<int>>(3).Then(1, static (_, _) => Task.CompletedTask);
        Task<Result<None>> tFailed = Task.FromResult<Result<int>>(3).Then(FailTask);
        Task<Result<int>> tProblem = Task.FromResult<Result<int>>(3).Then(FindTask);

        Task<Result<int>> vValue = Task.FromResult<Result<int>>(3).Then(x => ValueTask.FromResult(x + 1));
        Task<Result<int>> vResult = Task.FromResult<Result<int>>(3).Then(x => ValueTask.FromResult<Result<int>>(x + 1));
        Task<Result<None>> vNone = Task.FromResult<Result<int>>(3).Then(_ => ValueTask.CompletedTask);
        Task<Result<int>> vValueState = Task.FromResult<Result<int>>(3).Then(1, static (state, x) => ValueTask.FromResult(state + x));
        Task<Result<int>> vResultState = Task.FromResult<Result<int>>(3).Then(1, static (state, x) => ValueTask.FromResult<Result<int>>(state + x));
        Task<Result<None>> vNoneState = Task.FromResult<Result<int>>(3).Then(1, static (_, _) => ValueTask.CompletedTask);
        Task<Result<None>> vFailed = Task.FromResult<Result<int>>(3).Then(FailValueTask);
        Task<Result<int>> vProblem = Task.FromResult<Result<int>>(3).Then(FindValueTask);

        Task<Result<int>> lambda = Task.FromResult<Result<int>>(3).Then(async x => { await Task.Yield(); return x + 1; });
        Task<Result<None>> noneLambda = Task.FromResult<Result<int>>(3).Then(async _ => { await Task.Yield(); });

        await Assert.That(await tValue).IsEqualTo(4);
        await Assert.That(await tResult).IsEqualTo(4);
        await Assert.That(await tValueState).IsEqualTo(4);
        await Assert.That(await tResultState).IsEqualTo(4);
        await Assert.That(await vValue).IsEqualTo(4);
        await Assert.That(await vResult).IsEqualTo(4);
        await Assert.That(await vValueState).IsEqualTo(4);
        await Assert.That(await vResultState).IsEqualTo(4);
        await Assert.That(await lambda).IsEqualTo(4);
        await Assert.That((await tNone).IsOk()).IsTrue();
        await Assert.That((await tNoneState).IsOk()).IsTrue();
        await Assert.That((await vNone).IsOk()).IsTrue();
        await Assert.That((await vNoneState).IsOk()).IsTrue();
        await Assert.That((await noneLambda).IsOk()).IsTrue();
        await Assert.That((await tFailed).IsEr(out var tFailedProblem) && tFailedProblem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That((await vFailed).IsEr(out var vFailedProblem) && vFailedProblem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That((await tProblem).IsEr(out var tProblemFound) && tProblemFound.Type == "NotFound").IsTrue();
        await Assert.That((await vProblem).IsEr(out var vProblemFound) && vProblemFound.Type == "NotFound").IsTrue();
    }

    [Test]
    public async Task Then_on_a_value_task_of_a_result_awaits_a_step_without_a_token()
    {
        ValueTask<Result<int>> tValue = ValueTask.FromResult<Result<int>>(3).Then(x => Task.FromResult(x + 1));
        ValueTask<Result<int>> tResult = ValueTask.FromResult<Result<int>>(3).Then(x => Task.FromResult<Result<int>>(x + 1));
        ValueTask<Result<None>> tNone = ValueTask.FromResult<Result<int>>(3).Then(_ => Task.CompletedTask);
        ValueTask<Result<int>> tValueState = ValueTask.FromResult<Result<int>>(3).Then(1, static (state, x) => Task.FromResult(state + x));
        ValueTask<Result<int>> tResultState = ValueTask.FromResult<Result<int>>(3).Then(1, static (state, x) => Task.FromResult<Result<int>>(state + x));
        ValueTask<Result<None>> tNoneState = ValueTask.FromResult<Result<int>>(3).Then(1, static (_, _) => Task.CompletedTask);
        ValueTask<Result<None>> tFailed = ValueTask.FromResult<Result<int>>(3).Then(FailTask);
        ValueTask<Result<int>> tProblem = ValueTask.FromResult<Result<int>>(3).Then(FindTask);

        ValueTask<Result<int>> vValue = ValueTask.FromResult<Result<int>>(3).Then(x => ValueTask.FromResult(x + 1));
        ValueTask<Result<int>> vResult = ValueTask.FromResult<Result<int>>(3).Then(x => ValueTask.FromResult<Result<int>>(x + 1));
        ValueTask<Result<None>> vNone = ValueTask.FromResult<Result<int>>(3).Then(_ => ValueTask.CompletedTask);
        ValueTask<Result<int>> vValueState = ValueTask.FromResult<Result<int>>(3).Then(1, static (state, x) => ValueTask.FromResult(state + x));
        ValueTask<Result<int>> vResultState = ValueTask.FromResult<Result<int>>(3).Then(1, static (state, x) => ValueTask.FromResult<Result<int>>(state + x));
        ValueTask<Result<None>> vNoneState = ValueTask.FromResult<Result<int>>(3).Then(1, static (_, _) => ValueTask.CompletedTask);
        ValueTask<Result<None>> vFailed = ValueTask.FromResult<Result<int>>(3).Then(FailValueTask);
        ValueTask<Result<int>> vProblem = ValueTask.FromResult<Result<int>>(3).Then(FindValueTask);

        ValueTask<Result<int>> lambda = ValueTask.FromResult<Result<int>>(3).Then(async x => { await Task.Yield(); return x + 1; });
        ValueTask<Result<None>> noneLambda = ValueTask.FromResult<Result<int>>(3).Then(async _ => { await Task.Yield(); });

        await Assert.That(await tValue).IsEqualTo(4);
        await Assert.That(await tResult).IsEqualTo(4);
        await Assert.That(await tValueState).IsEqualTo(4);
        await Assert.That(await tResultState).IsEqualTo(4);
        await Assert.That(await vValue).IsEqualTo(4);
        await Assert.That(await vResult).IsEqualTo(4);
        await Assert.That(await vValueState).IsEqualTo(4);
        await Assert.That(await vResultState).IsEqualTo(4);
        await Assert.That(await lambda).IsEqualTo(4);
        await Assert.That((await tNone).IsOk()).IsTrue();
        await Assert.That((await tNoneState).IsOk()).IsTrue();
        await Assert.That((await vNone).IsOk()).IsTrue();
        await Assert.That((await vNoneState).IsOk()).IsTrue();
        await Assert.That((await noneLambda).IsOk()).IsTrue();
        await Assert.That((await tFailed).IsEr(out var tFailedProblem) && tFailedProblem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That((await vFailed).IsEr(out var vFailedProblem) && vFailedProblem.Is<InvalidOperationException>()).IsTrue();
        await Assert.That((await tProblem).IsEr(out var tProblemFound) && tProblemFound.Type == "NotFound").IsTrue();
        await Assert.That((await vProblem).IsEr(out var vProblemFound) && vProblemFound.Type == "NotFound").IsTrue();
    }

    private static async Task FailTask(int x) { await Task.Yield(); throw new InvalidOperationException(); }

    private static async ValueTask FailValueTask(int x) { await Task.Yield(); throw new InvalidOperationException(); }

    private static Task<Result<int>> FindTask(int x) => Task.FromResult<Result<int>>(Problem.New("NotFound"));

    private static ValueTask<Result<int>> FindValueTask(int x) => ValueTask.FromResult<Result<int>>(Problem.New("NotFound"));

    [Test]
    public async Task From_and_ToResult_flatten_a_result()
    {
        Result<int> notFound = Problem.New("NotFound");

        Result<int>[] results =
        [
            Result.From(() => notFound),
            Result.From(notFound, static state => state),
            await Result.From(() => FindTask(1)),
            await Result.From(1, FindTask),
            await FindTask(1).ToResult(),
            await Result.From(async () => { await Task.Yield(); return notFound; }),
            await Result.From(() => FindValueTask(1)),
            await Result.From(1, FindValueTask),
            await FindValueTask(1).ToResult(),
        ];
        Result<int>[] thrown =
        [
            Result.From(Result<int> () => throw new InvalidOperationException()),
            await Task.FromException<Result<int>>(new InvalidOperationException()).ToResult(),
            await ValueTask.FromException<Result<int>>(new InvalidOperationException()).ToResult(),
        ];

        foreach (var result in results)
            await Assert.That(result).IsEqualTo(notFound);
        foreach (var result in thrown)
            await Assert.That(result.IsEr(out var problem) && problem.Is<InvalidOperationException>()).IsTrue();
    }

    [Test]
    public async Task A_null_delegate_throws_before_a_task_is_returned()
    {
        Result<int> result = 3;
        var task = Task.FromResult(result);
        var valueTask = ValueTask.FromResult(result);

        await Assert.That(() => { _ = Result.From(0, (Func<int, Task<int>>)null!); }).Throws<ArgumentNullException>();
        await Assert.That(() => { _ = Result.From(0, (Func<int, ValueTask>)null!); }).Throws<ArgumentNullException>();
        await Assert.That(() => { _ = result.Then(0, (Func<int, int, Task<int>>)null!); }).Throws<ArgumentNullException>();
        await Assert.That(() => { _ = task.Then(0, (Func<int, int, int>)null!); }).Throws<ArgumentNullException>();
        await Assert.That(() => { _ = task.Then((Func<int, ValueTask>)null!); }).Throws<ArgumentNullException>();
        await Assert.That(() => { _ = valueTask.Then(0, (Func<int, int, Result<int>>)null!); }).Throws<ArgumentNullException>();
        await Assert.That(() => { _ = ((Task<Result<int>>)null!).Then(x => x); }).Throws<ArgumentNullException>();
    }

    [Test]
    [Arguments(true, "ok 3")]
    [Arguments(false, "er NotFound")]
    public async Task Match_returns_the_case_function_value(bool isOk, string expected)
    {
        Result<int> result = isOk ? 3 : Problem.New("NotFound");

        await Assert.That(result.Match(x => $"ok {x}", problem => $"er {problem.Type}")).IsEqualTo(expected);
    }

    [Test]
    public async Task Result_json_writes_an_ok_value_under_ok()
    {
        Result<Order> result = new Order("A-1", 3);

        var json = JsonSerializer.Serialize(result, TestJson.Default.ResultOrder);

        await Assert.That(json).IsEqualTo("""{"ok":{"id":"A-1","quantity":3}}""");
        await Assert.That(JsonSerializer.Deserialize(json, TestJson.Default.ResultOrder)).IsEqualTo(result);
    }

    [Test]
    public async Task Result_json_writes_a_single_value_under_ok()
    {
        Result<int> number = 5;
        Result<string> text = "A-1";

        var numberJson = JsonSerializer.Serialize(number, TestJson.Default.ResultInt32);
        var textJson = JsonSerializer.Serialize(text, TestJson.Default.ResultString);

        await Assert.That(numberJson).IsEqualTo("""{"ok":5}""");
        await Assert.That(textJson).IsEqualTo("""{"ok":"A-1"}""");
        await Assert.That(JsonSerializer.Deserialize(numberJson, TestJson.Default.ResultInt32)).IsEqualTo(number);
        await Assert.That(JsonSerializer.Deserialize(textJson, TestJson.Default.ResultString)).IsEqualTo(text);
    }

    [Test]
    public async Task Result_json_writes_a_problem_under_er()
    {
        Result<Order> result = Problem.New("NotFound", 404);

        var json = JsonSerializer.Serialize(result, TestJson.Default.ResultOrder);

        await Assert.That(json).IsEqualTo("""{"er":{"type":"NotFound","status":404}}""");
        await Assert.That(JsonSerializer.Deserialize(json, TestJson.Default.ResultOrder)).IsEqualTo(result);
    }

    [Test]
    public async Task Result_json_writes_a_default_result_as_the_uninitialized_problem()
    {
        var json = JsonSerializer.Serialize(default(Result<Order>), TestJson.Default.ResultOrder);

        await Assert.That(json).IsEqualTo("""{"er":{"type":"Uninitialized","status":500,"title":"The result was not initialized."}}""");
    }

    [Test]
    public async Task Result_json_round_trips_a_nested_result()
    {
        Result<Result<int>> result = (Result<int>)Problem.New("NotFound");

        var json = JsonSerializer.Serialize(result, TestJson.Default.ResultResultInt32);

        await Assert.That(json).IsEqualTo("""{"ok":{"er":{"type":"NotFound"}}}""");
        await Assert.That(JsonSerializer.Deserialize(json, TestJson.Default.ResultResultInt32)).IsEqualTo(result);
    }

    [Test]
    public async Task Result_json_reads_its_key_ignoring_case_when_the_options_do()
    {
        const string json = """{"OK":"a"}""";

        await Assert.That(JsonSerializer.Deserialize(json, TestJson.Default.ResultString)).IsEqualTo("a");
        await Assert.That(JsonSerializer.Deserialize("""{"Er":{"type":"NotFound"}}""", TestJson.Default.ResultString)).IsEqualTo(Problem.New("NotFound"));
        await Assert.That(() => JsonSerializer.Deserialize(json, CaseSensitiveJson.Default.ResultString)).Throws<JsonException>();
    }

    [Test]
    [Arguments("[]")]
    [Arguments("{}")]
    [Arguments("""{"value":1}""")]
    [Arguments("""{"ok":null}""")]
    [Arguments("""{"er":null}""")]
    [Arguments("""{"ok":"a","er":{"type":"NotFound"}}""")]
    public async Task Result_json_rejects_anything_but_one_ok_or_er_key(string json)
    {
        await Assert.That(() => JsonSerializer.Deserialize(json, TestJson.Default.ResultString)).Throws<JsonException>();
    }
}
