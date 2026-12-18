namespace NewBitLabs.Primitives.Test;

/// <summary>
/// <see cref="Some{T}"/>: the value case of <see cref="Result{T}"/> and <see cref="Option{T}"/>.
/// </summary>
public sealed class SomeTests
{
    [Test]
    public async Task Some_converts_to_and_from_its_value()
    {
        Some<int> some = 3;
        int value = some;

        await Assert.That(value).IsEqualTo(3);
        await Assert.That(some.ToString()).IsEqualTo("3");
    }

    [Test]
    public async Task A_default_some_of_a_reference_type_has_no_text()
    {
        await Assert.That(default(Some<string>).ToString()).IsNull();
    }
}
