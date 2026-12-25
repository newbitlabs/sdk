# NewBitLabs.Primitives

[![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Primitives)](https://www.nuget.org/packages/NewBitLabs.Primitives)

NewBitLabs.Primitives is a library of core types for .NET apps. It contains `Result<T>`, a value or a `Problem`,
returned instead of throwing; `Option<T>`, a value or `None`, used instead of `null`; and `Problem`, problem details
after RFC 9457 that serialize to JSON and record on OpenTelemetry spans.

```csharp
Result<Order> Find(string id) => orders.TryGetValue(id, out var order) ? order : Problem.New("NotFound", 404);

if (!Find(id).IsOk(out var order, out var problem)) return problem;

var text = Find(id) switch
{
    Some<Order> some => some.Value.Number,
    Problem problem => problem.Type,
};
```

## Result

A C# union of `Some<T>` and `Problem`: a `switch` must handle both, without boxing the value. A value, a `Some<T>`, a
`Problem` or an `Exception` converts to a result; `default` holds `Problem.Uninitialized`.

| Member | Returns |
|---|---|
| `IsOk()`, `IsOk(out value)`, `IsOk(out value, out problem)` | `true` when ok |
| `IsEr()`, `IsEr(out problem)`, `IsEr(out problem, out value)` | `true` when a problem |
| `var (value, problem) = result` | one of the two set |
| `==`, `Equals` | both ok with equal values, or both problems of the same `Type` |

Code generic over the result type uses `IResultUnion<TSelf>` (`NewBitLabs.Primitives.Abstract`).

## Option

A C# union of `Some<T>` and `None`. A value, a `Some<T>` or `None` converts to an option; `null` and `default` are
`None`. `ToOption()` converts a `Nullable<T>`.

```csharp
Option<string> nickname = nicknames.GetValueOrDefault(id);

var text = nickname switch
{
    Some<string> some => some.Value,
    None => "anonymous",
};
```

| Member | Returns |
|---|---|
| `IsSome()`, `IsSome(out value)`, `IsNone()` | `true` when it has a value, or not |
| `Match(some, none)` | the value of `some` or `none` |
| `ToResult(problem)` | an ok result of the value, or `problem` |

## Creating and chaining

| Member | Returns |
|---|---|
| `Result.Ok(value)`, `Result.Ok()` | an ok result; `Ok()` is a `Result<None>` |
| `Result.From(factory)`, `task.ToResult()` | the value or result, or the problem of what is thrown |
| the same, on a delegate, `Task` or `ValueTask` without a value | a `Result<None>`: `None`, or the problem of what is thrown |
| `result.Then(step)` | when ok, the step's value or result, sync or async; otherwise the problem |
| `resultTask.Then(step)` | the same on a `Task<Result<T>>` or `ValueTask<Result<T>>`, once awaited; always returns that task's type |
| `result.Match(ok, er)` | the value of `ok` or `er` |

`From` and `Then` turn what is thrown into its problem, and take a `state` argument for a `static` delegate. An `async`
lambda picks the `Task` overload; name it `valueTask:` for a `ValueTask`. A step returns a value, a result or nothing,
which gives a `Result<None>`, or a `Task` or `ValueTask` of these. It uses a `CancellationToken` by capturing it, or from
`state`:

```csharp
await orders.Find(id).Then(order => orders.PriceAsync(order, ct));
await orders.Find(id).Then((orders, ct), static (state, order) => state.orders.PriceAsync(order, state.ct));
```

## Problem

Problem details after [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457): `Type`, `Status`, `Title`, `Detail` and
`Extensions`, plus the `Exception` that caused it, which is not serialized. Problems are equal by `Type`.

```csharp
var notFound = Problem.New("NotFound", 404, detail: "No order 'A-1'.");
Problem failed = exception; // the exception's type name and message
```

`Extensions` holds extension members as `JsonElement`s; `WithExtension` and `WithExtensions` return a copy with them
set. Apps add their well-known problems and typed members in `extension(Problem)` blocks:

```csharp
public static class Problems
{
    private static readonly Problem notFound = Problem.New("NotFound", 404, "The resource was not found.");

    extension(Problem)
    {
        public static Problem NotFound => notFound;
    }

    extension(Problem problem)
    {
        public Problem WithFailures(ImmutableArray<Failure> failures) =>
            problem.WithExtension("validationFailures", failures, AppJson.Default.ImmutableArrayFailure);
    }
}
```

`problem.Is(Problem.NotFound, …)` matches by `Type`, and `problem.Is<OperationCanceledException>()` by the exception's
type. `ProblemException` (`NewBitLabs.Primitives.Common`) carries a problem where a result can't be returned; `From`,
`Then` and the conversions from an exception give back the problem it carries.

## Spans

`problem.AddToSpan()` records the problem on `Activity.Current`, and `activity.WithProblem(problem)`
(`System.Diagnostics`) on a given span, as an `exception` event with its detail, type, status, extensions and exception.
The span's status becomes an error when `Status` is 500 and up, or with `setError: true`; `setError: false` records
nothing.

```csharp
return Problem.New("NotFound", 404).AddToSpan();
```

Each error is also counted in `newbitlabs.problems`, once the meter is added:

```csharp
builder.Services.AddOpenTelemetry().WithMetrics(metrics => metrics.AddMeter(Metrics.MeterName));
```

## JSON

| Type | JSON |
|---|---|
| `Result<T>` | `{"ok": value}` or `{"er": problem}` |
| `Option<T>` | the value, or `null` when empty |
| `None` | `null` |
| `Problem` | `type`, `status`, `title`, `detail` and each extension as top-level members, `null` ones left out |

Reading follows `PropertyNameCaseInsensitive` and `AllowDuplicateProperties`. A missing option member reads as `None`,
and `JsonIgnoreCondition.WhenWritingDefault` leaves `None` out.

With a source-generated context, list `T` and `Problem` next to `Result<T>`, and `T` next to `Option<T>`:

```csharp
[JsonSerializable(typeof(Result<Order>))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Problem))]
partial class AppJson : JsonSerializerContext;
```

## Guidelines

The package ships the agent skill `skills/newbitlabs-primitives/SKILL.md`, with the rules for code using it. The
repository's samples, `NewBitLabs.Primitives.Sample` and its native AOT build `NewBitLabs.Primitives.Sample.Aot`, run
each feature.
