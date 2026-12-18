using System.Text.Json;

namespace NewBitLabs.Primitives.Test;

/// <summary>
/// <see cref="None"/>: one value, <c>null</c> in JSON.
/// </summary>
public sealed class NoneTests
{
    [Test]
    public async Task None_is_one_value()
    {
        var other = default(None);
        None? none = null;

        await Assert.That(None.Value == other).IsTrue();
        await Assert.That(None.Value != other).IsFalse();
        await Assert.That(none == None.Value).IsFalse();
        await Assert.That(none != None.Value).IsTrue();
        await Assert.That(none == null).IsTrue();
        await Assert.That(None.Value.Equals((object)other)).IsTrue();
        await Assert.That(None.Value.Equals((object)1)).IsFalse();
        await Assert.That(None.Value.CompareTo(other)).IsEqualTo(0);
        await Assert.That(None.Value.ToString()).IsEqualTo("None");
    }

    [Test]
    public async Task None_json_is_null()
    {
        var json = JsonSerializer.Serialize(Result.Ok(), TestJson.Default.ResultNone);

        await Assert.That(json).IsEqualTo("""{"ok":null}""");
        await Assert.That(JsonSerializer.Deserialize(json, TestJson.Default.ResultNone).IsOk()).IsTrue();
        await Assert.That(JsonSerializer.Serialize(None.Value, TestJson.Default.None)).IsEqualTo("null");
        await Assert.That(JsonSerializer.Deserialize("null", TestJson.Default.None)).IsEqualTo(None.Value);
        await Assert.That(() => JsonSerializer.Deserialize("{}", TestJson.Default.None)).Throws<JsonException>();
    }
}
