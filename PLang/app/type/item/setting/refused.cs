namespace app.type.item.setting;

/// <summary>
/// A setting whose saved row was refused — it doesn't verify, or no reader takes its shape: still its setting, born
/// with its type and path, refused. The settings hand it out in the setting's place, decided as they build it. Every
/// read answers why (<see cref="Why"/>) — an option, whether it is on, its rows, the whole written out or passed on, a
/// typed open (<see cref="Opened"/>) — and never the defaults. A write starts from the defaults
/// (<see cref="Defaults"/>): the defaults' own set, then the new row saved in the refused one's place; the refused row
/// is never read.
/// </summary>
internal sealed class refused : @this
{
    /// <summary>Born holding <paramref name="why"/> and the setting's <paramref name="defaults"/> — its type and path the
    /// defaults' own.</summary>
    internal refused(global::app.error.@this why, @this defaults)
        : base(defaults.Path, defaults.Type) => (Why, Defaults) = (why, defaults);

    /// <summary>Why the saved row was refused, and how it is set again: every read's answer.</summary>
    internal global::app.error.@this Why { get; }

    /// <summary>The setting's class at its defaults — nothing of the refused row, nothing of this run: what a write
    /// starts from.</summary>
    internal @this Defaults { get; }

    /// <summary>Opened as a setting, it answers why — never a setting a reader holds.</summary>
    internal override @this? Opened(global::app.data.@this data)
    {
        data.Fail(Why);
        return null;
    }

    /// <summary>Read — whether it is on, its rows — it answers why it was refused.</summary>
    internal override @this Readable => throw new global::app.error.AppException(Why);

    /// <summary>Every option, its path and its rows are reads: why it was refused.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        => new(parent.Context.Error(Why));

    /// <summary>Written out or passed on whole, it is a read: why it was refused.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
        => throw new global::app.error.AppException(Why);

    /// <summary>A JSON Lines record of it is a read: why it was refused.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.item.kind.jsonl.Writer writer)
        => throw new global::app.error.AppException(Why);

    /// <summary>Writes an option as the defaults' own set does (this run's value, its checks, an actor's own denied),
    /// then saves the defaults with that option — nothing of this run's other values — as the writer's new row in the
    /// refused one's place, signed by its signer, and says so on the debug channel. Its answer is itself: where the
    /// rebuild of the path it was written through stops.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex,
        object? value, global::app.actor.context.@this context)
    {
        var written = await Defaults.Set(key, isIndex, value, context);
        if (!written.Success) return written;
        // an option that isn't the class's own (one a module's actions take) is no part of the row: it stays as it is
        if (await (await Defaults.With(key, value, context)).Value() is not @this setting) return context.Ok(this);
        var saved = await context.Setting.Save(setting);
        if (!saved.Success) return saved;
        await (context.App.debug?.Write(
            $"settings: '{Defaults.Path}' had a saved row that was refused ({Why.Message}) — replaced by a new row from its defaults and '{key}'",
            context) ?? System.Threading.Tasks.Task.CompletedTask);
        // an address, as any setting: the answer is where the rebuild stops — the next read builds from the new row
        return context.Ok(this);
    }
}
