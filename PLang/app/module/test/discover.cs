namespace app.module.test;

/// <summary>
/// The tests under a folder: every <c>*.test.goal</c> file, a fresh one as its test, a stale one naming why
/// (<see cref="app.test.list.@this.Discover"/> — discovery is the test list's). Returns a list&lt;test&gt;
/// that test.start consumes.
/// </summary>
[Action("discover")]
public partial class discover : IContext
{
    /// <summary>Where the tests are found — each a folder to walk or a .test.goal, in order; the app's root when none is
    /// named (<c>%!app.test.path%</c> unwritten). AuthGate(Read) enforces in-root vs prompt-or-deny.</summary>
    public partial data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>? Path { get; init; }

    /// <summary>Filename pattern. Default matches PLang test convention.</summary>
    [Default("*.test.goal")]
    public partial data.@this<global::app.type.item.text.@this> Pattern { get; init; }

    /// <summary>Whether the tests in subfolders are found too — included, unless the step skips them.</summary>
    [Default(global::app.type.item.path.subfolder.include)]
    public partial data.@this<global::app.type.item.choice.@this<global::app.type.item.path.subfolder>> Subfolder { get; init; }

    public async Task<data.@this<global::app.type.item.list.@this<global::app.test.@this>>> Start()
    {
        if (Context.App.test is not { } testing)
            return Context.Error<global::app.type.item.list.@this<global::app.test.@this>>(new NotTesting());
        var roots = (Path is null ? null : await Path.Value())
            ?? new global::app.type.item.list.@this<global::app.type.item.path.@this>([new data.@this("", Context.App.filesystem.root, context: Context)],
                Context.App.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.path.@this>)]);
        return data.@this<global::app.type.item.list.@this<global::app.test.@this>>.From(
            await testing.list.Discover(roots, Pattern, Subfolder, Context));
    }
}
