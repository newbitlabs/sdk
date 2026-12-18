# NewBitLabs.Primitives.Sample

Walks through `Result<T>`, `Option<T>` and `Problem` on an in-memory order store, one section per feature:

| Section | Shows |
|---|---|
| Matching | `switch` over `Some<T>` and `Problem` |
| Early return | `IsOk(out value, out problem)`, `problem.Is(…)` for known problems |
| Option | `switch` over `Some<T>` and `None`, `null` converting to `None`, `ToOption()` on an `int?`, `ToResult(problem)` |
| Chaining | `Then` mapping and binding, `Match`, `Result.From`, an awaited `Then` whose factory throws and `Is<TException>()` on its problem, an awaited `Then` step returning a result |
| Extensions | `Problems.cs`: well-known problems and a `ValidationFailures` member over `Extensions`, in `extension(Problem)` blocks |
| JSON | `{"ok": value}` / `{"er": problem}` round trips through a source-generated context (`SampleJson.cs`), for an object and for a single value (`{"ok": 5}`, `{"ok": "A-1"}`) |
| Spans | the `exception` event and its tags, through an `ActivityListener`: `AddToSpan()` for a validation problem (no error status), `AddToSpan(setError: true)` for a thrown exception |

`NewBitLabs.Primitives.Sample.Aot` compiles the same sources with `PublishAot`, so trim and AOT warnings fail its build; publishing it natively needs the [native AOT prerequisites](https://aka.ms/nativeaot-prerequisites).

```shell
dotnet run --project sample/NewBitLabs.Primitives.Sample
dotnet publish sample/NewBitLabs.Primitives.Sample.Aot
```
