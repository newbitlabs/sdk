using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using NewBitLabs.Primitives;
namespace System.Diagnostics;

/// <summary>
/// Provides members recording a <see cref="Problem"/> on an <see cref="Activity"/>.
/// </summary>
public static class ProblemActivityExtensions
{
    /// <param name="activity">The activity, or <see langword="null"/> when it was not created.</param>
    extension(Activity? activity)
    {
        /// <summary>
        /// Records <paramref name="problem"/> as an <c>exception</c> event with <paramref name="tags"/> at
        /// <paramref name="timestamp"/>; returns the activity.
        /// </summary>
        /// <remarks>
        /// The event is named "exception" and carries "exception.message" (<see cref="Problem.Detail"/>),
        /// "exception.type" (<see cref="Problem.Type"/>), "problem.status" and
        /// "problem.{key}" for each <see cref="Problem.Extensions"/> entry (a string as is, anything else as raw JSON). With an <see cref="Problem.Exception"/> it also carries
        /// "exception.stacktrace", "exception.inner.type" and, when it differs from the detail,
        /// "exception.inner.message". A key in <paramref name="tags"/> takes precedence over any of these.
        /// <paramref name="setError"/>, by default when <see cref="Problem.Status"/> is 500 and up, also sets the status to
        /// <see cref="ActivityStatusCode.Error"/> and counts the problem in <see cref="NewBitLabs.Primitives.Common.Metrics"/>; <see langword="false"/>
        /// records nothing. On a <see langword="null"/> activity nothing is recorded, and on one without
        /// <see cref="Activity.IsAllDataRequested"/> no event is added, but an error is still counted.
        /// </remarks>
        [return: NotNullIfNotNull(nameof(activity))]
        public Activity? WithProblem(Problem problem, bool? setError = null, in TagList tags = default, DateTimeOffset timestamp = default)
        {
            ArgumentNullException.ThrowIfNull(problem);
            if (setError is false)
            {
                return activity;
            }

            var isError = setError is true || problem.Status >= 500;
            if (activity is null)
            {
                if (isError)
                {
                    NewBitLabs.Primitives.Common.Metrics.Record(problem, null);
                }

                return null;
            }
            if (isError)
            {
                activity.SetStatus(ActivityStatusCode.Error, problem.ToString());
                NewBitLabs.Primitives.Common.Metrics.Record(problem, activity);
            }
            if (!activity.IsAllDataRequested)
            {
                return activity;
            }

            TagList problemTags = tags;

            TryAdd(ref problemTags, "exception.message", problem.Detail);
            TryAdd(ref problemTags, "exception.type", problem.Type);
            TryAdd(ref problemTags, "problem.status", problem.Status);
            if (problem.Exception is { } ex)
            {
                TryAdd(ref problemTags, "exception.stacktrace", ex.ToString());
                TryAdd(ref problemTags, "exception.inner.type", ex.GetType().ToString());

                // Detail usually is the exception's message already.
                if (ex.Message != problem.Detail)
                {
                    TryAdd(ref problemTags, "exception.inner.message", ex.Message);
                }
            }
            foreach (var (key, element) in problem.Extensions)
            {
                TryAdd(ref problemTags, "problem." + key, element.ValueKind == JsonValueKind.String ? element.GetString() : element.GetRawText());
            }

            return activity.AddEvent(new ActivityEvent("exception", timestamp, [.. problemTags]));
        }
    }

    private static void TryAdd(ref TagList tags, string key, object? value)
    {
        foreach (var tag in tags)
        {
            if (tag.Key == key)
            {
                return;
            }
        }

        tags.Add(key, value);
    }
}
