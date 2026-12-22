#!
#:sdk Cake.Sdk
#:property TargetFramework=net11.0
#:project src/NewBitLabs.Cake
#:property IncludeAdditionalFiles=src/NewBitLabs.Cake/**/*.task.cs

var rootProject = "cake.proj";
var srcProject = "src/dirs.proj";
var testProject = "test/dirs.proj";
var sampleProject = "sample/dirs.proj";
var buildSettings = new DotNetMSBuildSettings().SetConfiguration("Release");

var target = Argument<string>("target");
var package = ApplyPackageArgument(buildSettings);
var samples = HasArgument("samples");
ApplyPreReleaseArgument(buildSettings);

if (VNext(target, package, Argument("increment", "patch")))
{
    return;
}
if (package is not null)
{
    Information("Package: {0}, Version: v{1}", package, MinVer(tagPrefix: $"{package}-v"));
    var minVer = AddMinVerTask(tagPrefix: $"{package}-v");
}

var renovate = AddRenovateTask();

var restore = Task("Restore")
    .Does(() => DotNetRestore(rootProject, new()
    {
        MSBuildSettings = buildSettings
    }));

var build = Task("Build")
    .IsDependentOn(restore)
    .Does(() => DotNetBuild(rootProject, new()
    {
        MSBuildSettings = buildSettings,
        NoRestore = true,
    }));

var pack = Task("Pack")
    .IsDependentOn(build)
    .Does(() => CleanDirectory("packages"))
    .Does(() => DotNetPack(srcProject, new()
    {
        MSBuildSettings = buildSettings,
        NoRestore = true,
        NoBuild = true,
    }));

var test = Task("Test")
    .IsDependentOn(pack)
    .Does(() => DotNetBuild(testProject, new()
    {
        MSBuildSettings = buildSettings,
        NoRestore = true,
        ArgumentCustomization = args => args.Append("-t:Test"),
    }));

var buildSamples = Task("Build-Samples")
    .WithCriteria(samples)
    .IsDependentOn(build)
    .Does(() => DotNetBuild(sampleProject, new()
    {
        MSBuildSettings = buildSettings,
    }));

var pullRequest = Task("Pull-Request")
    .IsDependentOn(build)
    .IsDependentOn(buildSamples)
    .IsDependentOn(test);

var checkVersion = AddCheckVersionTask(
        tagPrefix: package is null ? "v" : $"{package.ToLowerInvariant()}-v"
    )
    .IsDependentOn(pack);

var publish = AddNugetPushTask()
    .IsDependentOn(build)
    .IsDependentOn(test)
    .IsDependentOn(pack)
    .IsDependentOn(checkVersion);

RunTarget(target);
