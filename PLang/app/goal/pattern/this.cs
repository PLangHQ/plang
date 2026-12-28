namespace app.goal.pattern;

/// <summary>
/// The goals a glob names — <c>%!app.goal["/api/*"]%</c>, what the goal list answers for a name with a wildcard: never
/// the goals that match today, so a goal loaded later under <c>/api/</c> is named too. An event bound on it runs for each
/// goal it names (each goal answers whether it is, <see cref="global::app.type.item.@this.Is(@this)"/>). It has no steps,
/// and it never runs: its path is the glob.
/// </summary>
public sealed class @this : global::app.goal.@this
{
    private readonly global::app.type.item.path.Glob _glob;

    // the app whose goals it names, as the app itself asks
    private readonly global::app.actor.context.@this _context;

    /// <summary>The goals <paramref name="glob"/> names, rooted as a plang path is: <c>/api/*</c> from the app's root,
    /// <c>api/*</c> in <paramref name="folder"/>, the folder of the goal whose step names it (the root when none does).</summary>
    internal @this(string glob, global::app.type.item.path.@this? folder, global::app.type.list.@this types,
        global::app.actor.context.@this context) : base(types)
    {
        _context = context;
        Path = !glob.StartsWith('/') && folder is { } at ? at.Combine(glob)
            : global::app.type.item.path.@this.Resolve(glob.StartsWith('/') ? glob : "/" + glob, context);
        // its name, and the glob the matcher reads, are the path as written
        Name = Path.Raw;
        _glob = new(Path.Raw, global::app.type.item.path.@this.RootComparison);
    }

    /// <summary>Whether <paramref name="goal"/> is one this glob names, by its address (<c>/api/Orders</c>).</summary>
    internal bool Matches(global::app.goal.@this goal) => goal.Address is { } address && _glob.Matches(address);

    /// <summary>The goals this glob names now: the app's own public ones. A private goal is its file's to call, and
    /// plang's own (<c>/system/</c>) are in no folder of the app's.</summary>
    internal override async IAsyncEnumerable<global::app.goal.@this> Each()
    {
        var setting = new global::app.type.item.dict.@this(_context.App.type.list[typeof(global::app.type.item.dict.@this)])
            .Set("os", false);
        await foreach (var goal in _context.App.goal.list.Walk(setting, _context))
            if (goal.Parent == null && Matches(goal)) yield return goal;
    }

    /// <summary>An event bound on a pattern runs for each goal it names.</summary>
    internal override bool Has(global::app.type.item.@this item) => item.Is(this);

    /// <summary>A pattern stands for each goal it names.</summary>
    internal override bool IsMany => true;

    /// <summary>A pattern names goals; it doesn't run.</summary>
    public override Task<global::app.data.@this> Start(global::app.actor.context.@this context, IEnumerable<global::app.data.@this>? parameters)
        => Task.FromResult(context.Error(new global::app.error.@this(
            $"'{Name}' is a pattern of goals: it names them, it doesn't run", "NotAGoal", 400)));
}
