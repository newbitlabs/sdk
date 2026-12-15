namespace Lib.Test;

public sealed class GreeterTests
{
    [Test]
    public async Task Hello() => await Assert.That(Greeter.Hello()).IsEqualTo("Hello");
}
