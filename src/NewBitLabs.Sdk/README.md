# NewBitLabs.Sdk

[![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Sdk)](https://www.nuget.org/packages/NewBitLabs.Sdk)

NewBitLabs.Sdk is an MSBuild SDK for New Bit Labs .NET repos. It contains the build, package and symbol defaults; it has
no assembly and is resolved before restore.

A repo sets its values (authors, URLs, license, description) once in `Directory.Build.props` and gets:

- compiler defaults: latest C#, nullable, implicit usings, shared `NoWarn` and `WarningsAsErrors`;
- Sealant: classes not sealed, static, abstract or marked unsealed are errors (`SEAL0001`), unless `NblUseSealant=false`;
- XML documentation in packages, with a warning for each public member without docs;
- trim, AOT and single-file warnings as errors, at build and at publish, unless `NblAotWarningsAsErrors=false`;
- all output under `artifacts/`, packages under `packages/`;
- central package management, with MinVer versioning from git tags;
- symbol packages, Source Link and reproducible CI builds;
- Traversal projects on the newest .NET of the SDK instead of `net45`, without inherited package references;
- package metadata for packable projects: license, project and release URLs, copyright, description, tags, and the root `README.md` and `Icon.png` when present;
- app metadata for deployable projects (`IsDeployable=true`): copyright and description in the assembly and file version resource; license, project URL and description in container image labels.

## Usage

`global.json`:

```json
{
  "msbuild-sdks": {
    "NewBitLabs.Sdk": "1.0.0"
  }
}
```

`Directory.Build.props`: the SDK and the repo values. Projects keep their own SDK (`Microsoft.NET.Sdk`, ...).

```xml
<Project Sdk="NewBitLabs.Sdk">
  <PropertyGroup>
    <Authors>New Bit Labs</Authors>
    <OrganizationUrl>https://github.com/newbitlabs</OrganizationUrl>
    <RepositoryName>sdk</RepositoryName>
    <RepositoryType>git</RepositoryType>
    <RepositoryLicense>MIT</RepositoryLicense>
    <RepositoryDescription>MSBuild SDK and Cake helpers shared by New Bit Labs .NET repos</RepositoryDescription>
    <RepositoryTags>msbuild;sdk;cake;build</RepositoryTags>
    <Year>2026</Year>
  </PropertyGroup>
</Project>
```

Or an `Sdk` element:

```xml
<Project>
  <Sdk Name="NewBitLabs.Sdk" />
  <PropertyGroup>
    ...
  </PropertyGroup>
</Project>
```

`Directory.Packages.props` holds only `PackageVersion` items; central package management is on by default.

## Sdk.props

Defaults, each applied only when the property is empty.

| Area | Values |
|---|---|
| Common | `LangVersion=latest`, `Nullable=enable`, `ImplicitUsings=true`, `Configuration=Debug`, shared `NoWarn` and `WarningsAsErrors` |
| Errors | Non-exhaustive switch expressions (`CS8509`), nullable warnings, tasks not awaited (`CS4014`; a discard `_ = Task()` is allowed), classes not sealed, static, abstract or marked unsealed (`SEAL0001`). A switch handling every named enum value but no `_` arm stays a warning (`CS8524`) |
| Analyzers | `Sealant` as `GlobalPackageReference` while `NblUseSealant=true` (default); `false` in `Directory.Build.props` or the project body removes it |
| Versioning | `MinVerTagPrefix=v`, `MinVerDefaultPreReleaseIdentifiers=dev`; `MinVer` as `GlobalPackageReference` |
| Output | `UseArtifactsOutput`, `ArtifactsPath=<root>/artifacts/<project path>`, `PackageOutputPath=<root>/packages` |
| Packages | `IsPackable=false`, `ManagePackageVersionsCentrally=true` |
| Apps | `IsDeployable=false`; see [Deployable projects](#deployable-projects) |
| Symbols | `DebugType=portable`, `IncludeSymbols`, `SymbolPackageFormat=snupkg`, `EmbedUntrackedSources` |
| Reproducible builds | `PublishRepositoryUrl=true`; `ContinuousIntegrationBuild=true` and `RepositoryBranch` (e.g. `refs/heads/main`, `v1.2.3`, `pr5`) from the build server's variables, as DotNet.ReproducibleBuilds does: GitHub Actions, Azure Pipelines, GitLab CI, AppVeyor, TeamCity, Travis CI, CircleCI, Buddy, and `CI=true` for detection. Any other server: set the environment variable `RepositoryBranch` |
| Traversal | `TargetFramework=net$(NETCoreAppMaximumVersion)` on Traversal projects, inherited `PackageReference` items removed; see [Traversal projects](#traversal-projects) |

`<root>` is `NblRepositoryRoot`: the folder of the nearest `global.json`.

## Traversal projects

The Traversal SDK defaults `TargetFramework` to `net45`. A `dirs.proj` then fails restore with NU1202 for package references it inherits from a `Directory.Build.props`, such as TUnit, and gets pre-.NET 8 defaults, such as Debug for `dotnet publish` ([microsoft/MSBuildSdks#602](https://github.com/microsoft/MSBuildSdks/issues/602)).

`Sdk.props` sets `TargetFramework` of Traversal projects to the newest .NET of the SDK, `net$(NETCoreAppMaximumVersion)`, as proposed upstream in [microsoft/MSBuildSdks#610](https://github.com/microsoft/MSBuildSdks/pull/610). A `TargetFramework` set in the Traversal project wins.

`NewBitLabs.Sdk.Traversal.props` removes the `PackageReference` items a Traversal project inherits from a `Directory.Build.props`, so a `test/Directory.Build.props` can reference TUnit without a condition. Restoring and building TUnit in a `dirs.proj` would otherwise flag vulnerable packages the runtime already provides (NU1903). Package references in the Traversal project itself and `GlobalPackageReference` items are kept.

`Sdk.props` imports it through `CustomAfterTraversalProps`: after every `Directory.Build.props`, before the project body. The Traversal SDK imports one file there; a `CustomAfterTraversalProps` set before the `Sdk.props` import is imported from `NewBitLabs.Sdk.Traversal.props`.

## NewBitLabs.Sdk.Before.targets

Imported by `Sdk.props` through `BeforeMicrosoftNETSdkTargets`: after the project body, before Microsoft.NET.Sdk reads its compiler settings. A value set by the project is kept.

| Property | Value |
|---|---|
| `GenerateDocumentationFile` | `true` for packable projects: the package gets `<assembly>.xml` next to the assembly, for IntelliSense descriptions, and public members without docs warn (`CS1591`) |
| `NblAotWarningsAsErrors` | `true`; `false` in `Directory.Build.props` or the project body turns off the two rows below and the `GlobalAnalyzerConfigFiles` item, leaving trim and AOT warnings as warnings |
| `ILLinkTreatWarningsAsErrors`, `IlcTreatWarningsAsErrors` | `true` while `NblAotWarningsAsErrors=true`: trim and AOT warnings fail `PublishTrimmed` and `PublishAot` |

| Item | Value |
|---|---|
| `GlobalAnalyzerConfigFiles` | `NewBitLabs.Sdk.globalconfig`: `IDE0039` (use local function), `IDE0052` (remove unread private member), `IDE0060` (remove unused parameter), `IDE0130` (namespace does not match folder) and `IDE0290` (use primary constructor) are off, in the IDE as in the build; a rule set in `.editorconfig` still applies |
| `GlobalAnalyzerConfigFiles` | `NewBitLabs.Sdk.Aot.globalconfig` while `NblAotWarningsAsErrors=true`: the `Trimming`, `AOT` and `SingleFile` analyzer categories (IL2xxx, IL3xxx, IL4xxx) are errors in projects that enable them (`IsAotCompatible`, `IsTrimmable`, `PublishAot`, `PublishTrimmed`). A rule set in `.editorconfig` and `[UnconditionalSuppressMessage]` still apply |

## NewBitLabs.Sdk.targets

Imported by `Sdk.props` after the project body, so a value set by the project is kept. (`Sdk.targets` is empty: `<Project Sdk>` imports it before the project body.)

- Per-framework builds: through `CustomAfterDirectoryBuildTargets`, after `Directory.Build.targets`.
- Outer build of a `TargetFrameworks` project, where pack runs: through `CustomAfterMicrosoftCommonCrossTargetingTargets`, before `Directory.Build.targets`, so values set there are not seen. MSBuild imports that list only if every file in it exists: one missing file, from any source, leaves these values out of such packages.

| Property | From |
|---|---|
| `RepositoryUrl` | `$(OrganizationUrl)/$(RepositoryName)` |
| `PackageProjectUrl` | `RepositoryUrl` |
| `Copyright` | `Copyright (c) $(Year) $(Authors)` |
| `PackageLicenseExpression` | `RepositoryLicense`, unless `PackageLicenseFile` is set |
| `Description` | `RepositoryDescription` |
| `PackageDescription` | `Description`, else `RepositoryDescription` |
| `PackageTags` | `RepositoryTags` |
| `PackageReleaseNotes` | `$(RepositoryUrl)/releases` |

| Project | Gets |
|---|---|
| Packable (`IsPackable=true`) | Every row except `Description` |
| Deployable (`IsDeployable=true`) | `RepositoryUrl`, `PackageProjectUrl`, `Copyright`, `PackageLicenseExpression`, `Description` |
| Neither | `RepositoryUrl` |

### Deployable projects

`IsDeployable=true` in the project marks an app that ships as an executable or a container image. Not detected from `OutputType`: test and build-script projects are executables too.

| Value | Ends up in |
|---|---|
| `Copyright` | `AssemblyCopyrightAttribute`; file version resource `LegalCopyright` |
| `Description` | `AssemblyDescriptionAttribute`; file version resource `Comments`; container labels `org.opencontainers.image.description` and `org.opencontainers.artifact.description` |
| `PackageProjectUrl` | Container labels `org.opencontainers.image.url` and `org.opencontainers.image.documentation` |
| `PackageLicenseExpression` | Container label `org.opencontainers.image.licenses` |

The .NET SDK fills the rest from values every project has: `Authors` (`Company`, `image.authors`), version and commit from MinVer and Source Link (`InformationalVersion`, `image.version`, `image.source`, `image.revision`). `Product` and `AssemblyTitle` stay `AssemblyName`; `Title` (`image.title`) is set per project when needed.

Readme and icon:

| Project sets | Packed |
|---|---|
| Nothing | `<root>/README.md` and `<root>/Icon.png`, if they exist |
| `PackageReadmeFile` | That path relative to the project, at the same package path, if it exists |
| `PackageIcon` | That path relative to the project, at the same package path, if it exists |
| Its own `None` item with `Pack="true"` for that file | Replaced by an equivalent item: packed once, as without the SDK |
