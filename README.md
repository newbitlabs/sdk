# SDK

Shared build tooling and application logic for .NET repos.
- Reusalbe build, packaging, versioning and release setup using cake and msbuild sdk.
- Packages such as Diagnostics (Traces, Metric, Logs) and Primitives (Result, None etc.)

## Packages

- **[NewBitLabs.Cake](src/NewBitLabs.Cake/README.md)** [![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Cake)](https://www.nuget.org/packages/NewBitLabs.Cake)\
  Aliases and task helpers for a repo's Cake.Sdk build script (`cake.cs`): MinVer versions, a publish version guard, NuGet push, Renovate, npm
- **[NewBitLabs.Diagnostics](src/NewBitLabs.Diagnostics/README.md)** [![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Diagnostics)](https://www.nuget.org/packages/NewBitLabs.Diagnostics)\
  Trace, metric and log sources for a type: an `ActivitySource`, a `Meter` and a logger behind static members, with span, tag and interpolated log helpers
- **[NewBitLabs.Primitives](src/NewBitLabs.Primitives/README.md)** [![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Primitives)](https://www.nuget.org/packages/NewBitLabs.Primitives)\
  `Result<T>` and `Option<T>` unions with creation/chaining helpers and JSON support. A `None` type and a  `Problem` (RFC 9457 problem details) with span and metric recording
- **[NewBitLabs.Sdk](src/NewBitLabs.Sdk/README.md)** [![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Sdk)](https://www.nuget.org/packages/NewBitLabs.Sdk)\
  MSBuild SDK for a repo's `Directory.Build.props`: compiler defaults, artifacts layout, central package management, MinVer versioning, symbols and Source Link, package and app metadata (license, URLs, copyright, description, readme, icon) from a few repo values

## Repository

| Path | Contents |
|---|---|
| `src/` | All projects that are published. |
| `test/` | TUnit tests. Fixture repos built against the packed packages, with Verify snapshots |
| `sample/` | Console apps using the libraries |
| `cake.cs` | This repo's build file (restore, build, pack, test, publish) |

## Build

This repo builds with its own SDK source: the root `Directory.Build.props` imports `src/NewBitLabs.Sdk/Sdk/Sdk.props` by path.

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

A tag on `main` publishes `X.Y.Z`. A manual run publishes a pre-release of the chosen package from any branch, with the chosen pre-release identifiers (default `dev`), e.g. `1.2.4-dev.17.5` (run 17, 5 commits after the last tag) or `1.2.4-preview.17.5`. On a commit with the package's tag, MinVer packs `X.Y.Z` and the manual run fails; that version publishes from the tag's run.
