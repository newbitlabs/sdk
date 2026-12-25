---
name: newbitlabs-primitives
description: Rules for code using NewBitLabs.Primitives - reading Result<T> and Option<T>, choosing between them, chaining with From and Then, checking a Problem, throwing ProblemException, and recording a Problem on a span. Use when writing or reviewing code that returns, reads or records a Result, Option or Problem.
---

[result-read]
|value only:`IsOk(out value)`; a problem is a no-op
|problem only:`IsEr(out problem)`
|each branch uses one:`IsOk(out value, out problem)`
|every case in one expression:`switch` over `Some<T>` and `Problem`, or `Some<T>` and `None`
|both stored, no check right after:`var (value, problem) = result;`; a `value is null` check right after means `IsOk` or `IsEr` fits
|value type:`Deconstruct`'s `value` is `T`, not `Nullable<T>`: on a problem it holds the type's default

[type-choice]
|Option<T>:a missing value is normal and needs no reason
|Result<T>:the caller needs the reason
|Nullable<T>:becomes an option with `ToOption()`, not a `HasValue` check
|ProblemException:only where a result can't be returned; the boundary catching it returns its problem

[chain]
|throwing code:in `Result.From(…)`, each next step in `Then`; both turn what is thrown, cancellation included, into its problem: their delegates have no `try`/`catch`
|returning Result<T>:flattened by `From`, `ToResult()` and `Then`, sync or async: return the result as is
|From or ToResult():`Result.From(LoadAsync)` or `Result.From(() => LoadAsync(id))` runs the call and catches everything; `task.ToResult()` is for a task already started: in `LoadAsync(id).ToResult()`, what a method that is not `async` throws before returning its task escapes
|task in a block lambda:returned or awaited: `() => SaveAsync()` or `async () => { await SaveAsync(); }`; `() => { SaveAsync(); }` compiles as a delegate returning nothing and loses its failure
|async chain:`Then` also runs on a `Task<Result<T>>` or `ValueTask<Result<T>>`: await once, at the end; the chain keeps its task type
|step with a token:captured, `x => LoadAsync(x, ct)`, or in the state of a `static` lambda
|async lambda:picks the `Task` overload; name the argument `valueTask:` for a `ValueTask`

[problem-check]
|well-known:static members of the app's `extension(Problem)` block (`public static Problem NotFound => notFound;`); each occurrence is `Problem.NotFound with { Detail = … }`
|by type:`problem.Is(Problem.NotFound, Problem.Conflict)` matches `Type` only
|by exception:`problem.Is<TException>()` matches the type and its base types: `Is<OperationCanceledException>()` covers `TaskCanceledException`

[problem-span]|a problem is recorded once, on the span where it is created
|creator:records it with `AddToSpan`: a `catch` turning an exception into one, or code returning one it builds; the default sets the error from status 500 up; `setError: true` for an unexpected failure without a status, such as `Problem.New(ex)`
|returned by a call:passed on, never recorded again
|no span of its own:returns it unrecorded; the caller owning the span records it and chooses `setError`
|boundary:one converting exceptions to problems, such as middleware, records the ones it converts, not a returned problem or one a `ProblemException` carries
