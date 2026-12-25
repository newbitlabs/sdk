# NewBitLabs.Cake

[![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Cake)](https://www.nuget.org/packages/NewBitLabs.Cake)

NewBitLabs.Cake is a library of aliases and task helpers for [Cake.Sdk](https://www.nuget.org/packages/Cake.Sdk) build scripts (`cake.cs`), loaded with `#:package`.

```csharp
#:sdk Cake.Sdk
#:package NewBitLabs.Cake

AddMinVerTask();
Task("Script").Does(() => Information("Script version: {0}", GetInformationalVersion()));

RunTarget(Argument<string>("target"));
```

With central package management (on by default with NewBitLabs.Sdk), a version on `#:package` fails restore with NU1008, set the version in `Directory.Packages.props`:

```xml
<PackageVersion Include="NewBitLabs.Cake" Version="1.0.0" />
```

## Aliases

Compiled; Cake.Sdk generates the `Program` proxies. MinVer defaults: tag prefix `v`, auto-increment `patch`, pre-release identifiers `dev`. `autoIncrement` is `patch` or `fix`, `minor` or `feat`, `major` or `break`, case ignored.

| Alias | Runs |
|---|---|
| `MinVer(tagPrefix, autoIncrement, defaultPreReleaseIdentifiers)` | `minver-cli` via `dotnet tool exec`; returns the current version, e.g. `1.2.4-dev.3` |
| `VNext(target, package, autoIncrement)` | When `target` is `vnext` (case ignored), logs the `MinVer` version with its tag prefix: `{package}/v`, `package` lowercased, or `v` without one; e.g. `VNext: sdk/v1.2.4-dev.3` for package `Sdk`, and returns `true`; else `false`. A script returns on `true`, before `RunTarget` |
| `ApplyPackageArgument(settings)` | Reads `--package` in the spelling of its folder `src/*.<package>`, matched ignoring case (e.g. `Sdk` for `--package=sdk`), or `null`; fails unless such a folder exists; sets it as the MSBuild property `Package` on `settings`. For repos selecting one of several packages |
| `RequirePackageArgument(settings)` | As `ApplyPackageArgument`, but fails when `--package` is not given; never `null` |
| `ApplyPreReleaseArgument(settings)` | Reads `--prerelease`, else `PRERELEASE`, else `MinVerDefaultPreReleaseIdentifiers` (environment variables, names matched ignoring case like MSBuild properties), lowercased, or `null`; fails unless SemVer pre-release identifiers (e.g. `preview`, `rc.1`) or when `MinVerDefaultPreReleaseIdentifiers` differs; sets it as the MSBuild property `MinVerDefaultPreReleaseIdentifiers` on `settings`. MinVer appends the commit height, e.g. `1.2.4-preview.5` |
| `GetBuildRepository()` | The build server, the tag or branch it builds (a pull request's source branch) and whether it is a pull request, from GitHub Actions, Azure Pipelines or GitLab CI variables; no tag or branch on any other server or locally |
| `SetStepSummary($"...")` | Adds an interpolated Markdown string to the step summary on GitHub Actions, nothing when it is empty; anywhere else does nothing, without evaluating the interpolated expressions |
| `RequireEnvironmentVariable(variable, hint)` | The environment variable's value; fails when it is not set or empty, with `hint` appended to the message |
| `GetInformationalVersion()` | The build script's `AssemblyInformationalVersionAttribute`, e.g. `1.2.4-dev.3+<commit>` with MinVer |
| `Npm(workingDirectory, arguments)` | `npm` |
| `Renovate(repository, platform, dryRun)` | `npx renovate@<version>`, a pinned version |

## Task helpers

Source files compiled into the script's `Program`, only in a Cake.Sdk app (a project referencing Cake.Generator). Other projects, such as Cake Frosting, get only the aliases.

| Helper | Task | Arguments |
|---|---|---|
| `AddMinVerTask(name, tagPrefix)` | Logs the `MinVer` version | `--increment=patch\|minor\|major` or `fix\|feat\|break` |
| `AddCheckVersionTask(name, packages, tagPrefix)` | Fails unless every package has the tag's version without `tagPrefix` (a tag build, from `GetBuildRepository`) or a pre-release version (any other build). For repos tagging several packages with their own prefixes | The build server's variables |
| `AddNugetPushTask(name, packages)` | `dotnet nuget push`; on GitHub Actions, a step summary of each package and version, linked to its page when the feed's service index has a `PackageDetailsUriTemplate` (nuget.org does), the ref and the commit | `--nuget-source` or `NUGET_SOURCE`; `NUGET_API_KEY` |
| `AddRenovateTask(name)` | Renovate | `--repository`, `--platform` or `RENOVATE_PLATFORM`, `--dry-run`; `RENOVATE_TOKEN` |

A `.task.cs` file extends `public static partial class Program`, in its feature's folder next to the aliases it calls: a `<Name>.task.cs` adding `Add<Name>Task`, or a private helper the tasks share. Files ending in `.task.cs` are packed into `build/Tasks/`, keeping their folders, and never compiled into the library.

Requires .NET 11.
