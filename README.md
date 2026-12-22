# SDK

The New Bit Labs software development kit: shared build tooling for .NET repos, published as NuGet packages. A repo pins them once and gets the same build, packaging, versioning and release setup as every other New Bit Labs repo; libraries add runtime packages such as NewBitLabs.Diagnostics and NewBitLabs.Primitives.

| Package | Version | What it does | README |
|---|---|---|---|
| NewBitLabs.Cake | [![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Cake)](https://www.nuget.org/packages/NewBitLabs.Cake) | Aliases and task helpers for a repo's Cake.Sdk build script (`cake.cs`): MinVer versions, a publish version guard, NuGet push, Renovate, npm | [Usage](src/NewBitLabs.Cake/README.md) |
| NewBitLabs.Diagnostics | [![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Diagnostics)](https://www.nuget.org/packages/NewBitLabs.Diagnostics) | Trace, metric and log sources for a type: an `ActivitySource`, a `Meter` and a logger behind static members, with span, tag and interpolated log helpers | [Usage](src/NewBitLabs.Diagnostics/README.md) |
| NewBitLabs.Primitives | [![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Primitives)](https://www.nuget.org/packages/NewBitLabs.Primitives) | `Result<T>`, a union of `Some<T>` and `Problem`, with creation and chaining helpers, and `Option<T>`, a union of `Some<T>` and `None`, both with JSON support, plus `Problem` (RFC 9457 problem details) with span and metric recording and `ProblemException` | [Usage](src/NewBitLabs.Primitives/README.md) |
| NewBitLabs.Sdk | [![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Sdk)](https://www.nuget.org/packages/NewBitLabs.Sdk) | MSBuild SDK for a repo's `Directory.Build.props`: compiler defaults, artifacts layout, central package management, MinVer versioning, symbols and Source Link, and package and app metadata (license, URLs, copyright, description, readme, icon) from a few repo values | [Usage](src/NewBitLabs.Sdk/README.md) |

Each package README has its usage.

## Repository

| Path | Contents |
|---|---|
| `src/NewBitLabs.Cake` | Cake aliases (compiled) and task helpers (`Tasks/`, packed as source) |
| `src/NewBitLabs.Diagnostics` | Trace, metric and log sources |
| `src/NewBitLabs.Primitives` | `Result<T>`, `Option<T>`, `Problem` |
| `src/NewBitLabs.Sdk` | MSBuild SDK: `Sdk/Sdk.props`, `Sdk/NewBitLabs.Sdk.targets` |
| `test/` | TUnit tests: fixture repos built against the packed packages, with Verify snapshots, for Cake and Sdk; unit tests for Diagnostics and Primitives |
| `sample/` | Console apps using Diagnostics and Primitives, referenced by project |
| `cake.cs` | This repo's build: restore, build, pack, test, publish |

This repo builds with its own SDK source: the root `Directory.Build.props` imports `src/NewBitLabs.Sdk/Sdk/Sdk.props` by path.

## Build

```shell
dotnet cake.cs --target=pull-request [--package=Cake|Diagnostics|Primitives|Sdk] [--samples]
```

`--package` builds, packs and tests one package; without it, all of them. `--samples` also builds the package's sample, if any, or all of them; the Pull Request workflow passes it. Tests run on the packages in `packages/`; from an IDE, run `dotnet cake.cs --target=pack` first.

## Release

Each package has its own tag prefix; MinVer versions it from its tags. [publish.yaml](.github/workflows/publish.yaml) publishes the package of the tag's prefix.

| Package | Tag |
|---|---|
| NewBitLabs.Cake | `cake/vX.Y.Z` |
| NewBitLabs.Diagnostics | `diagnostics/vX.Y.Z` |
| NewBitLabs.Primitives | `primitives/vX.Y.Z` |
| NewBitLabs.Sdk | `sdk/vX.Y.Z` |

A tag on `main` publishes `X.Y.Z`. A manual run publishes a pre-release of the chosen package from any branch, with the chosen pre-release identifiers (default `dev`), e.g. `1.2.4-dev.17.5` (run 17, 5 commits after the last tag) or `1.2.4-preview.17.5`.
