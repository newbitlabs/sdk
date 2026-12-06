# NewBitLabs.Sdk

[![NuGet](https://img.shields.io/nuget/v/NewBitLabs.Sdk)](https://www.nuget.org/packages/NewBitLabs.Sdk)

MSBuild SDK with the build, package and symbol defaults for New Bit Labs .NET repos. No assembly; resolved before restore.

A repo sets its values (authors, URLs, license, description) once in `Directory.Build.props` and gets:

- compiler defaults: latest C#, nullable, implicit usings, shared `NoWarn` and `WarningsAsErrors`;
- XML documentation in packages, with a warning for each public member without docs;
- all output under `artifacts/`, packages under `packages/`;
- central package management, with MinVer versioning from git tags;
- symbol packages, Source Link and reproducible CI builds;
- Traversal projects on the newest .NET of the SDK instead of `net45`;
- package metadata for packable projects: license, project and release URLs, copyright, description, tags, and the root `README.md` and `Icon.png` when present.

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
| Errors | Non-exhaustive switch expressions (`CS8509`), nullable warnings, tasks not awaited (`CS4014`; a discard `_ = Task()` is allowed). A switch handling every named enum value but no `_` arm stays a warning (`CS8524`) |
| Versioning | `MinVerTagPrefix=v`, `MinVerDefaultPreReleaseIdentifiers=dev`; `MinVer` as `GlobalPackageReference` |
| Output | `UseArtifactsOutput`, `ArtifactsPath=<root>/artifacts/<project path>`, `PackageOutputPath=<root>/packages` |
| Packages | `IsPackable=false`, `ManagePackageVersionsCentrally=true` |
| Symbols | `DebugType=portable`, `IncludeSymbols`, `SymbolPackageFormat=snupkg`, `EmbedUntrackedSources` |
| Reproducible builds | `PublishRepositoryUrl=true`; `ContinuousIntegrationBuild=true` when `CI`, `GITHUB_ACTIONS` or `TF_BUILD` is `true`; `RepositoryBranch` from `GITHUB_REF` |
| Traversal | `TargetFramework=net$(NETCoreAppMaximumVersion)` on Traversal projects; see [Traversal projects](#traversal-projects) |

`<root>` is `NblRepositoryRoot`: the folder of the nearest `global.json`.

## Traversal projects

The Traversal SDK defaults `TargetFramework` to `net45`. A `dirs.proj` then fails restore with NU1202 for package references it inherits from a `Directory.Build.props`, such as TUnit, and gets pre-.NET 8 defaults, such as Debug for `dotnet publish` ([microsoft/MSBuildSdks#602](https://github.com/microsoft/MSBuildSdks/issues/602)).

`Sdk.props` sets `TargetFramework` of Traversal projects to the newest .NET of the SDK, `net$(NETCoreAppMaximumVersion)`, as proposed upstream in [microsoft/MSBuildSdks#610](https://github.com/microsoft/MSBuildSdks/pull/610). A `TargetFramework` set in the Traversal project wins.

## NewBitLabs.Sdk.Before.targets

Imported by `Sdk.props` through `BeforeMicrosoftNETSdkTargets`: after the project body, before Microsoft.NET.Sdk reads its compiler settings. A value set by the project is kept.

| Property | Value |
|---|---|
| `GenerateDocumentationFile` | `true` for packable projects: the package gets `<assembly>.xml` next to the assembly, for IntelliSense descriptions, and public members without docs warn (`CS1591`) |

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
| `PackageDescription` | `Description`, else `RepositoryDescription` |
| `PackageTags` | `RepositoryTags` |
| `PackageReleaseNotes` | `$(RepositoryUrl)/releases` |

Package values apply to packable projects only.

Readme and icon:

| Project sets | Packed |
|---|---|
| Nothing | `<root>/README.md` and `<root>/Icon.png`, if they exist |
| `PackageReadmeFile` | That path relative to the project, at the same package path, if it exists |
| `PackageIcon` | That path relative to the project, at the same package path, if it exists |
| Its own `None` item with `Pack="true"` for that file | Replaced by an equivalent item: packed once, as without the SDK |
