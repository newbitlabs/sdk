using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using NewBitLabs.Primitives.Common;

namespace NewBitLabs.Primitives.Test;

/// <summary>
/// <see cref="Problem"/> and <see cref="ProblemException"/>, and their JSON.
/// </summary>
public sealed class ProblemTests
{
    [Test]
    public async Task Problems_are_equal_by_type()
    {
        await Assert.That(Problem.New("NotFound", 404) == Problem.New("NotFound", 410, "Gone")).IsTrue();
        await Assert.That(Problem.New("NotFound").GetHashCode()).IsEqualTo(Problem.New("NotFound", 404).GetHashCode());
        await Assert.That(Problem.New("NotFound") == Problem.New("Conflict")).IsFalse();
        await Assert.That(Problem.New("NotFound").Equals(null)).IsFalse();
    }

    [Test]
    public async Task A_problem_from_an_exception_takes_its_type_and_message()
    {
        var exception = new InvalidOperationException("broken");

        Problem problem = exception;

        await Assert.That(problem.Type).IsEqualTo("System.InvalidOperationException");
        await Assert.That(problem.Title).IsNull();
        await Assert.That(problem.Detail).IsEqualTo("broken");
        await Assert.That(problem.Status).IsNull();
        await Assert.That(problem.Exception).IsSameReferenceAs(exception);
        await Assert.That(Problem.New(exception)).IsEqualTo(problem);
    }

    [Test]
    public async Task New_sets_the_members()
    {
        var exception = new InvalidOperationException();

        var problem = Problem.New("NotFound", 404, "Not found", "No order", exception);

        await Assert.That(problem.Type).IsEqualTo("NotFound");
        await Assert.That(problem.Status).IsEqualTo(404);
        await Assert.That(problem.Title).IsEqualTo("Not found");
        await Assert.That(problem.Detail).IsEqualTo("No order");
        await Assert.That(problem.Exception).IsSameReferenceAs(exception);
        await Assert.That(problem.Extensions).IsEmpty();
    }

    [Test]
    public async Task ToString_lists_the_set_members()
    {
        await Assert.That(Problem.New("NotFound").ToString()).IsEqualTo("NotFound");
        await Assert.That(Problem.New("NotFound", 404).ToString()).IsEqualTo("NotFound (404)");
        await Assert.That(Problem.New("NotFound", detail: "No order").ToString()).IsEqualTo("NotFound: No order");
        await Assert.That(Problem.New("NotFound", 404, "Not found", "No order").ToString()).IsEqualTo("NotFound (404): Not found. No order");
        await Assert.That(Problem.New("NotFound", 404, "Not found.", "No order.").ToString()).IsEqualTo("NotFound (404): Not found. No order.");
    }

    [Test]
    public async Task With_keeps_the_extensions()
    {
        var problem = new Problem
        {
            Type = "Invalid",
            Extensions = ImmutableDictionary<string, JsonElement>.Empty.Add("count", JsonSerializer.SerializeToElement(2)),
        };

        var copy = problem with { Detail = "detail" };

        await Assert.That(copy.Extensions["count"].GetInt32()).IsEqualTo(2);
    }

    [Test]
    [Arguments("type")]
    [Arguments("status")]
    [Arguments("title")]
    [Arguments("detail")]
    public async Task Extensions_reject_a_problem_member(string key)
    {
        var extensions = ImmutableDictionary<string, JsonElement>.Empty.Add(key, JsonSerializer.SerializeToElement(1));

        await Assert.That(() => new Problem { Type = "Invalid", Extensions = extensions }).Throws<ArgumentException>();
    }

    [Test]
    public async Task Extensions_reject_null()
    {
        await Assert.That(() => new Problem { Type = "Invalid", Extensions = null! }).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task ProblemException_carries_the_problem()
    {
        var inner = new InvalidOperationException();
        var problem = Problem.New("NotFound", title: "Not found", detail: "No order", exception: inner);

        var exception = new ProblemException(problem);

        await Assert.That(exception.Problem).IsSameReferenceAs(problem);
        await Assert.That(exception.Message).IsEqualTo("NotFound: Not found. No order");
        await Assert.That(new ProblemException(Problem.New("NotFound")).Message).IsEqualTo("NotFound");
        await Assert.That(exception.InnerException).IsSameReferenceAs(inner);
    }

    [Test]
    public async Task Null_arguments_throw()
    {
        await Assert.That(() => Problem.New((string)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => Problem.New((Exception)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => new ProblemException(null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task A_problem_from_a_ProblemException_is_its_problem()
    {
        var problem = new Problem
        {
            Type = "NotFound",
            Status = 404,
            Title = "Not found",
            Detail = "No order",
            Exception = new InvalidOperationException(),
            Extensions = ImmutableDictionary<string, JsonElement>.Empty.Add("orderId", JsonSerializer.SerializeToElement("A-1")),
        };
        var exception = new ProblemException(problem);

        Problem converted = exception;

        await Assert.That(Problem.New(exception)).IsSameReferenceAs(problem);
        await Assert.That(converted).IsSameReferenceAs(problem);
        await Assert.That(Result.Er(exception)).IsSameReferenceAs(problem);
    }

    [Test]
    public async Task WithExtension_returns_a_copy_with_the_extension()
    {
        var problem = Problem.New("Invalid", 400);

        var withCount = problem.WithExtension("count", JsonSerializer.SerializeToElement(2));
        var withFields = withCount.WithExtension("fields", ["id"], TestJson.Default.StringArray);
        var replaced = withFields.WithExtension("count", JsonSerializer.SerializeToElement(3));

        await Assert.That(problem.Extensions).IsEmpty();
        await Assert.That(withCount.Status).IsEqualTo(400);
        await Assert.That(withCount.Extensions["count"].GetInt32()).IsEqualTo(2);
        await Assert.That(withFields.Extensions["fields"].GetRawText()).IsEqualTo("""["id"]""");
        await Assert.That(replaced.Extensions["count"].GetInt32()).IsEqualTo(3);
        await Assert.That(replaced.Extensions.Count).IsEqualTo(2);
    }

    [Test]
    public async Task WithExtension_serializes_with_the_options_or_the_defaults()
    {
        var problem = Problem.New("Invalid")
            .WithExtension("count", 2)
            .WithExtension("user", new { FirstName = "a" }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        await Assert.That(problem.Extensions["count"].GetInt32()).IsEqualTo(2);
        await Assert.That(problem.Extensions["user"].GetRawText()).IsEqualTo("""{"firstName":"a"}""");
    }

    [Test]
    public async Task WithExtensions_sets_each_the_last_winning()
    {
        var problem = Problem.New("Invalid").WithExtension("kept", JsonSerializer.SerializeToElement(true));

        var extended = problem.WithExtensions(
            ("count", JsonSerializer.SerializeToElement(2)),
            ("name", JsonSerializer.SerializeToElement("a")),
            ("count", JsonSerializer.SerializeToElement(3)));

        await Assert.That(extended.Extensions.Keys).IsEquivalentTo(["kept", "count", "name"]);
        await Assert.That(extended.Extensions["count"].GetInt32()).IsEqualTo(3);
        await Assert.That(problem.Extensions.Count).IsEqualTo(1);
    }

    [Test]
    public async Task WithExtension_and_WithExtensions_reject_a_problem_member_in_any_case()
    {
        var value = JsonSerializer.SerializeToElement(1);

        await Assert.That(() => Problem.New("Invalid").WithExtension("status", value)).Throws<ArgumentException>();
        await Assert.That(() => Problem.New("Invalid").WithExtensions(("count", value), ("type", value))).Throws<ArgumentException>();
        await Assert.That(() => Problem.New("Invalid").WithExtension("Type", value)).Throws<ArgumentException>();
        await Assert.That(() => Problem.New("Invalid").WithExtension("DETAIL", value)).Throws<ArgumentException>();
    }

    [Test]
    public async Task Is_matches_any_of_the_problems_by_type()
    {
        var notFound = Problem.New("NotFound", 404);
        var conflict = Problem.New("Conflict", 409);
        var problem = Problem.New("NotFound", 410, detail: "Gone");

        await Assert.That(problem.Is(notFound)).IsTrue();
        await Assert.That(problem.Is(conflict, notFound)).IsTrue();
        await Assert.That(problem.Is(conflict)).IsFalse();
        await Assert.That(problem.Is()).IsFalse();
    }

    [Test]
    public async Task Is_matches_the_exception_type_and_its_bases()
    {
        Problem canceled = new TaskCanceledException();

        await Assert.That(canceled.Is<TaskCanceledException>()).IsTrue();
        await Assert.That(canceled.Is<OperationCanceledException>()).IsTrue();
        await Assert.That(canceled.Is<InvalidOperationException>()).IsFalse();
        await Assert.That(Problem.New("NotFound").Is<Exception>()).IsFalse();
    }

    [Test]
    public async Task Problem_json_writes_extensions_as_top_level_members_and_leaves_out_nulls()
    {
        var problem = new Problem
        {
            Type = "Invalid",
            Detail = "Bad order",
            Exception = new InvalidOperationException(),
            Extensions = ImmutableDictionary<string, JsonElement>.Empty.Add("fields", JsonSerializer.SerializeToElement(new[] { "id" }, TestJson.Default.StringArray)),
        };

        var json = JsonSerializer.Serialize(problem, TestJson.Default.Problem);

        await Assert.That(json).IsEqualTo("""{"type":"Invalid","detail":"Bad order","fields":["id"]}""");
    }

    [Test]
    public async Task Problem_json_reads_unknown_members_as_extensions()
    {
        var problem = JsonSerializer.Deserialize("""{"type":"Invalid","status":400,"title":"t","detail":"d","fields":["id"],"count":2}""", TestJson.Default.Problem)!;

        await Assert.That(problem.Type).IsEqualTo("Invalid");
        await Assert.That(problem.Status).IsEqualTo(400);
        await Assert.That(problem.Title).IsEqualTo("t");
        await Assert.That(problem.Detail).IsEqualTo("d");
        await Assert.That(problem.Extensions.Keys).IsEquivalentTo(["fields", "count"]);
        await Assert.That(problem.Extensions["fields"].GetRawText()).IsEqualTo("""["id"]""");
        await Assert.That(problem.Extensions["count"].GetInt32()).IsEqualTo(2);
    }

    [Test]
    public async Task Problem_json_reads_members_ignoring_case_when_the_options_do()
    {
        const string json = """{"Type":"NotFound","Status":404}""";

        var insensitive = JsonSerializer.Deserialize(json, TestJson.Default.Problem)!;

        await Assert.That(insensitive.Type).IsEqualTo("NotFound");
        await Assert.That(insensitive.Status).IsEqualTo(404);
        await Assert.That(() => JsonSerializer.Deserialize(json, CaseSensitiveJson.Default.Problem)).Throws<JsonException>();
    }

    [Test]
    [Arguments("""{"type":"A","type":"B"}""")]
    [Arguments("""{"type":"A","Type":"B"}""")]
    [Arguments("""{"type":"A","x":1,"x":2}""")]
    public async Task Problem_json_rejects_a_repeated_member_when_duplicates_are_disallowed(string json)
    {
        var strict = new JsonSerializerOptions(TestJson.Default.Options) { AllowDuplicateProperties = false };
        var lenient = JsonSerializer.Deserialize(json, TestJson.Default.Problem);

        await Assert.That(() => JsonSerializer.Deserialize(json, (JsonTypeInfo<Problem>)strict.GetTypeInfo(typeof(Problem)))).Throws<JsonException>();
        await Assert.That(lenient).IsNotNull();
    }

    [Test]
    public async Task Problem_json_rejects_a_member_in_another_case_when_case_sensitive()
    {
        await Assert.That(() => JsonSerializer.Deserialize("""{"type":"NotFound","Type":"Other"}""", CaseSensitiveJson.Default.Problem)).Throws<JsonException>();
    }

    [Test]
    [Arguments("[]")]
    [Arguments("""{"status":404}""")]
    public async Task Problem_json_without_a_type_throws(string json)
    {
        await Assert.That(() => JsonSerializer.Deserialize(json, TestJson.Default.Problem)).Throws<JsonException>();
    }
}
