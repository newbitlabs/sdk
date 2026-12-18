namespace NewBitLabs.Primitives.Common;

/// <summary>
/// An exception carrying a <see cref="Problem"/>; its message is the problem's <see cref="Problem.ToString"/>, and its inner
/// exception the problem's <see cref="Problem.Exception"/>. Converted back to a problem, by <c>From</c>, <c>Then</c> or a
/// conversion from an exception, it gives the problem it carries.
/// </summary>
public sealed class ProblemException : Exception
{
    /// <summary>
    /// The problem carried.
    /// </summary>
    public Problem Problem { get; }

    /// <param name="problem">The problem to carry.</param>
    public ProblemException(Problem problem) : base((problem ?? throw new ArgumentNullException(nameof(problem))).ToString(), problem.Exception)
    {
        Problem = problem;
    }
}
