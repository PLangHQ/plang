using app.module.build.code;
using Goal = app.goal.@this;

namespace app.module.build;

/// <summary>
/// The goals under a folder, each read from its <c>.goal</c>. A folder the listing didn't go into is written as a
/// <c>FolderSkipped</c> warning on the build's "builder" channel: the goals in it aren't built.
/// </summary>
[Action("goals")]
public partial class goals : IContext
{
    public partial data.@this<global::app.type.item.path.@this> Path { get; init; }

    [Code]
    public partial IBuilder Builder { get; }

    public async Task<data.@this<global::app.type.item.list.@this<Goal>>> Start()
    {
        // Builder.Goals hands back a plang list<goal> — forward it, no peel.
        var result = await Builder.Goals(this);
        if (result.Properties["skipped"] is global::app.type.item.list.@this<global::app.type.item.path.@this> skipped)
            foreach (var folder in skipped.Items())
                await Warn(new global::app.error.@this(
                    $"the goals in {folder} are not built: it can't be read, isn't allowed, or is a link that leads back to a folder it is in", "FolderSkipped", 403));
        return data.@this<global::app.type.item.list.@this<Goal>>.From(result);
    }

    /// <summary>Says <paramref name="problem"/> as a warning of this action's; one composed in C# has no action to say it.</summary>
    internal Task Warn(global::app.error.@this problem) => __action?.Warn(problem, Context) ?? Task.CompletedTask;
}
