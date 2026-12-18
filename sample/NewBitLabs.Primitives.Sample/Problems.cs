using System.Collections.Immutable;
using System.Text.Json;

namespace NewBitLabs.Primitives.Sample;

/// <summary>
/// A validation failure of one property.
/// </summary>
public sealed record Failure(string Property, string Message);

/// <summary>
/// The app's well-known problems and its <c>validationFailures</c> extension.
/// </summary>
public static class Problems
{
    private const string validationFailuresKey = "validationFailures";

    private static readonly Problem notFound = Problem.New("NotFound", 404, "The resource was not found.");
    private static readonly Problem invalid = Problem.New("Invalid", 400, "The request is invalid.");
    private static readonly Problem conflict = Problem.New("Conflict", 409, "The request conflicts with the current state.");

    extension(Problem)
    {
        /// <summary>
        /// The resource does not exist.
        /// </summary>
        public static Problem NotFound => notFound;

        /// <summary>
        /// The input failed validation; see <c>ValidationFailures</c>.
        /// </summary>
        public static Problem Invalid => invalid;

        /// <summary>
        /// The current state does not allow the request.
        /// </summary>
        public static Problem Conflict => conflict;
    }

    extension(Problem problem)
    {
        /// <summary>
        /// The <c>validationFailures</c> extension, or empty.
        /// </summary>
        public ImmutableArray<Failure> ValidationFailures =>
            problem.Extensions.TryGetValue(validationFailuresKey, out var element)
                ? element.Deserialize(SampleJson.Default.ImmutableArrayFailure)
                : [];

        /// <summary>
        /// A copy carrying <paramref name="failures"/> as the <c>validationFailures</c> extension.
        /// </summary>
        public Problem WithValidationFailures(ImmutableArray<Failure> failures) =>
            problem.WithExtension(validationFailuresKey, failures, SampleJson.Default.ImmutableArrayFailure);
    }
}
