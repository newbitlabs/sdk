using System.Text.Json;

namespace NewBitLabs.Primitives.Test;

/// <summary>
/// <see cref="Option{T}"/>: a value or <see cref="None"/>, matched as a union, and its JSON.
/// </summary>
public sealed class OptionTests
{
    [Test]
    [Arguments("Annie", "some Annie")]
    [Arguments(null, "none")]
    public async Task Switch_matches_both_cases(string? nickname, string expected)
    {
        Option<string> option = nickname;

        var text = option switch
        {
            Some<string> some => $"some {some.Value}",
            None => "none",
        };

        await Assert.That(text).IsEqualTo(expected);
    }

    [Test]
    public async Task Conversions_and_default_give_the_cases()
    {
        Option<int> fromValue = 3;
        Option<int> fromSome = new Some<int>(3);
        Option<int> fromNone = None.Value;
        Option<string> fromNull = null;
        Option<string> fromNullSome = default(Some<string>);

        await Assert.That(fromValue.IsSome(out var value) && value == 3).IsTrue();
        await Assert.That(fromSome).IsEqualTo(fromValue);
        await Assert.That(fromNone.IsNone()).IsTrue();
        await Assert.That(default(Option<int>)).IsEqualTo(fromNone);
        await Assert.That(fromNull.IsNone()).IsTrue();
        await Assert.That(fromNullSome.IsNone()).IsTrue();
    }

    [Test]
    public async Task Match_and_ToResult_handle_both_cases()
    {
        Option<int> some = 3;
        Option<int> none = None.Value;
        var notFound = Problem.New("NotFound");

        await Assert.That(some.Match(x => x * 2, () => 0)).IsEqualTo(6);
        await Assert.That(none.Match(x => x * 2, () => 0)).IsEqualTo(0);
        await Assert.That(some.ToResult(notFound)).IsEqualTo(3);
        await Assert.That(none.ToResult(notFound).IsEr(out var problem) && ReferenceEquals(problem, notFound)).IsTrue();
        await Assert.That(() => some.ToResult(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => some.Match(null!, () => 0)).Throws<ArgumentNullException>();
        await Assert.That(() => some.Match(x => x, null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task A_nullable_value_converts_to_an_option()
    {
        int? three = 3;
        int? missing = null;

        await Assert.That(three.ToOption()).IsEqualTo((Option<int>)3);
        await Assert.That(missing.ToOption().IsNone()).IsTrue();
    }

    [Test]
    public async Task Options_are_equal_by_value_and_none()
    {
        Option<int> three = 3;
        Option<int> none = None.Value;

        await Assert.That(three == (Option<int>)3).IsTrue();
        await Assert.That(three != (Option<int>)4).IsTrue();
        await Assert.That(none == default).IsTrue();
        await Assert.That(three == none).IsFalse();
        await Assert.That(three.GetHashCode()).IsEqualTo(((Option<int>)3).GetHashCode());
        await Assert.That(three.ToString()).IsEqualTo("3");
        await Assert.That(none.ToString()).IsEqualTo("None");
    }

    [Test]
    public async Task Option_json_is_its_value_or_null()
    {
        var customer = new Customer("Ann", "Annie");
        var anonymous = new Customer("Bob", None.Value);

        var json = JsonSerializer.Serialize(customer, TestJson.Default.Customer);
        var noNickname = JsonSerializer.Serialize(anonymous, TestJson.Default.Customer);

        await Assert.That(json).IsEqualTo("""{"name":"Ann","nickname":"Annie"}""");
        await Assert.That(noNickname).IsEqualTo("""{"name":"Bob","nickname":null}""");
        await Assert.That(JsonSerializer.Deserialize(json, TestJson.Default.Customer)).IsEqualTo(customer);
        await Assert.That(JsonSerializer.Deserialize(noNickname, TestJson.Default.Customer)).IsEqualTo(anonymous);
        await Assert.That(JsonSerializer.Deserialize("""{"name":"Bob"}""", TestJson.Default.Customer)).IsEqualTo(anonymous);
        await Assert.That(JsonSerializer.Serialize(anonymous, IgnoreDefaultJson.Default.Customer)).IsEqualTo("""{"name":"Bob"}""");
        await Assert.That(JsonSerializer.Serialize((Option<int>)3, TestJson.Default.OptionInt32)).IsEqualTo("3");
    }
}
