using System.Diagnostics;

namespace NewBitLabs.Diagnostics.Test;

/// <summary>
/// <see cref="TagListExtensions"/>: tags are added only when their keys are not present.
/// </summary>
public sealed class TagListExtensionsTests
{
    [Test]
    public async Task TryAdd_skips_a_present_key()
    {
        var tags = new TagList { { "a", 1 } };

        tags.TryAdd("a", 2);
        tags.TryAdd("b", 3);

        await Assert.That(tags.ToArray()).IsEquivalentTo([new KeyValuePair<string, object?>("a", 1), new("b", 3)]);
    }

    [Test]
    [Arguments(2)]
    [Arguments(12)]
    public async Task TryAddRange_skips_present_keys(int count)
    {
        var tags = new TagList { { "k0", "kept" } };
        var candidates = Enumerable.Range(0, count).Select(i => ($"k{i}", (object?)i)).ToArray();

        tags.TryAddRange(candidates);

        KeyValuePair<string, object?>[] expected = [new("k0", "kept"), .. Enumerable.Range(1, count - 1).Select(i => new KeyValuePair<string, object?>($"k{i}", i))];
        await Assert.That(tags.ToArray()).IsEquivalentTo(expected);
    }

    [Test]
    public async Task TryAddRange_adds_a_repeated_key_once()
    {
        var tags = new TagList();

        tags.TryAddRange(("a", 1), ("b", 2), ("a", 3));

        await Assert.That(tags.ToArray()).IsEquivalentTo([new KeyValuePair<string, object?>("a", 1), new("b", 2)]);
    }
}
