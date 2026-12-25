#:sdk Cake.Sdk
#:property TargetFramework=net11.0
#:package NewBitLabs.Cake@{Version:NewBitLabs.Cake}

var target = Argument<string>("target");
if (VNext(target, Argument<string?>("package", null), Argument("increment", "patch")))
{
    return;
}

// Source helpers, compiled into this script's Program
AddMinVerTask();
AddCheckVersionTask();
AddNugetPushTask();

// Compiled aliases, called through the Program proxies Cake.Sdk generates
Task("Alias").Does(() =>
{
    Information("MinVer: {0}", MinVer());
    Information("InformationalVersion: {0}", GetInformationalVersion());
});

Task("Repository").Does(() => Information("Repository: {0}", GetBuildRepository()));

Task("Summary").Does(async () =>
{
    static async Task<string> Evaluate()
    {
        await System.Threading.Tasks.Task.Yield();
        Information("Evaluated");
        return "Lib";
    }

    SetStepSummary($"### {await Evaluate()} `{7:D3}` `{7,3}`");
    SetStepSummary($"{string.Empty}");
});

Task("RequireVariable").Does(() => Information("Variable: {0}", RequireEnvironmentVariable("LIB_KEY")));

Task("RequireVariableHint").Does(() => RequireEnvironmentVariable("LIB_KEY", "`--debug` needs none"));

Task("Package").Does(() =>
{
    var settings = new DotNetMSBuildSettings();
    Information("Package: {0}", ApplyPackageArgument(settings) ?? "all");
    Information("Property: {0}", settings.Properties.TryGetValue("Package", out var values) ? string.Join(";", values) : "none");
});

Task("RequirePackage").Does(() =>
{
    var settings = new DotNetMSBuildSettings();
    Information("Package: {0}", RequirePackageArgument(settings));
    Information("Property: {0}", string.Join(";", settings.Properties["Package"]));
});

Task("PreRelease").Does(() =>
{
    var settings = new DotNetMSBuildSettings();
    Information("PreRelease: {0}", ApplyPreReleaseArgument(settings) ?? "none");
    Information("Property: {0}", settings.Properties.TryGetValue("MinVerDefaultPreReleaseIdentifiers", out var values) ? string.Join(";", values) : "none");
});

RunTarget(target);
