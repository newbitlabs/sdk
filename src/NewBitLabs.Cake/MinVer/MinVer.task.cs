public static partial class Program
{
    /// <summary>
    /// Registers a task logging the <see cref="MinVerAliases.MinVer"/> version.
    /// Argument: <c>--increment=patch|minor|major</c> or <c>fix|feat|break</c> (default <c>patch</c>).
    /// </summary>
    /// <remarks>Example: <c>dotnet cake.cs --target=minver --increment=minor</c></remarks>
    public static CakeTaskBuilder AddMinVerTask(string name = "MinVer", string tagPrefix = "v")
    {
        var increment = Argument("increment", "patch");

        return Task(name)
            .Does(context => Information("Version: {0}", context.MinVer(tagPrefix, increment)));
    }
}
