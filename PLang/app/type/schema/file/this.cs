namespace app.type.schema.file;

/// <summary>
/// One schema file as it was read: the types it says, and the files it names. A change in any of those makes it another,
/// since its type is made of theirs. Every app under the one that keeps it shares it, so it holds nothing of the app that
/// read it.
/// </summary>
internal sealed class @this(item.path.@this path, item.path.@this.StatInfo stat)
{
    /// <summary>Where it is.</summary>
    internal item.path.@this Path => path;

    /// <summary>The types it says, each with whether a null is taken too (null when it doesn't say): the file's own under
    /// the empty name, the others under theirs in <c>$defs</c>. One with no type yet is being read.</summary>
    internal System.Collections.Generic.Dictionary<string, (global::app.type.@this? Type, bool? Nullable)> Says { get; } = [];

    /// <summary>The files it names (<c>$ref</c>).</summary>
    internal System.Collections.Generic.List<@this> Names { get; } = [];

    /// <summary>Whether one of its types goes by <paramref name="word"/>.</summary>
    internal bool Has(string word)
        => Says.Values.Any(said => string.Equals(said.Type?.Schema?.Name, word, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether it and every file it names, all the way, are as they were read.</summary>
    internal System.Threading.Tasks.Task<bool> IsCurrent(global::app.actor.context.@this context) => IsCurrent(context, []);

    // Two files may name each other: each is asked once.
    private async System.Threading.Tasks.Task<bool> IsCurrent(global::app.actor.context.@this context, System.Collections.Generic.HashSet<@this> asked)
    {
        if (!asked.Add(this)) return true;
        var now = await path.Stat(context);
        if (!now.Success || await now.Value() is not { } found || !stat.Same(found)) return false;
        foreach (var file in Names)
            if (!await file.IsCurrent(context, asked)) return false;
        return true;
    }
}
