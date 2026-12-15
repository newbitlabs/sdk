namespace NewBitLabs.Cake.Test;

/// <summary>
/// <see cref="PreRelease.Normalize"/>: SemVer 2.0 pre-release identifiers, lowercased; <see langword="null"/> when invalid.
/// </summary>
public sealed class PreReleaseTests
{
    [Test]
    [Arguments("dev", "dev")]
    [Arguments("Dev", "dev")]
    [Arguments("PREVIEW", "preview")]
    [Arguments("preview.1", "preview.1")]
    [Arguments("RC.1", "rc.1")]
    [Arguments("rc.final", "rc.final")]
    [Arguments("dev.0", "dev.0")]
    [Arguments("dev.17", "dev.17")]
    [Arguments("a.b.1.2", "a.b.1.2")]
    [Arguments("alpha.10.beta", "alpha.10.beta")]
    [Arguments("x.1.2.3.4.5.6.7.8.9", "x.1.2.3.4.5.6.7.8.9")]
    [Arguments("0", "0")]
    [Arguments("1", "1")]
    [Arguments("10", "10")]
    [Arguments("0.0", "0.0")]
    [Arguments("1a", "1a")]
    [Arguments("0a", "0a")]
    [Arguments("01a", "01a")]
    [Arguments("x-y", "x-y")]
    [Arguments("-", "-")]
    [Arguments("--dev", "--dev")]
    [Arguments("feature-Login-2", "feature-login-2")]
    [Arguments("A-1.B-2", "a-1.b-2")]
    public async Task Valid(string value, string expected) =>
        await Assert.That(PreRelease.Normalize(value)).IsEqualTo(expected);

    [Test]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments(" dev")]
    [Arguments("dev ")]
    [Arguments("pre view")]
    [Arguments("dev\n")]
    [Arguments("dev\t")]
    [Arguments(".")]
    [Arguments(".dev")]
    [Arguments("dev.")]
    [Arguments("dev..1")]
    [Arguments("01")]
    [Arguments("00")]
    [Arguments("dev.01")]
    [Arguments("dev.00")]
    [Arguments("dev_1")]
    [Arguments("dev+build.1")]
    [Arguments("feature/login")]
    [Arguments("dev,1")]
    [Arguments("dev!")]
    [Arguments("dév")]
    [Arguments("１")] // fullwidth digit one
    [Arguments("٣")] // Arabic-Indic digit three
    [Arguments("İ")] // capital I with dot above: lowercases to ASCII i plus a combining dot
    [Arguments("K")] // Kelvin sign: lowercases to ASCII k
    public async Task Invalid(string value) =>
        await Assert.That(PreRelease.Normalize(value)).IsNull();
}
