namespace app.module.setting.named;

/// <summary>
/// A setting that holds the app's own things by their names (its identities, its encryption keys): the ones in use, the
/// first the default, and the archived ones. It answers which is the default, one by name, and each change a copy of it
/// makes on itself. One is found by its own equality, and a change always places the one this setting holds, whatever
/// instance named it. These members read the lists without a context, so they answer on a setting that was loaded
/// (<see cref="Load"/>).
/// </summary>
public abstract class @this<T> : global::app.type.item.setting.module.@this
    where T : global::app.type.item.@this, global::app.type.item.ICreate<T>, INamed<T>
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    protected @this(global::app.type.@this type) : base(type) { }

    // the option the class saves the ones in use in, under its own name in the row
    private protected abstract global::app.type.item.list.@this<T> InUse { get; set; }

    /// <summary>The archived ones: used for nothing new (an identity signs no more, a key closes no more), still the app's
    /// (a key opens what it closed).</summary>
    [Out, Store] public global::app.type.item.list.@this<T> Archived { get; set; }

    // what one is called in an error: identity, encryption key
    private protected abstract string Word { get; }

    // the read of what the saved row holds, begun by the first asker; a copy's lists are made of what it read
    private Task<global::app.error.@this?>? _load;

    /// <summary>Reads each one the saved row holds, once, so the members below find it read; the answer is the error of one
    /// that doesn't read, null when all do. What is kept of the read holds <paramref name="context"/>, so it is the
    /// owner's, never an asker's.</summary>
    internal Task<global::app.error.@this?> Load(actor.context.@this context) => _load ??= Read(context);

    private async Task<global::app.error.@this?> Read(actor.context.@this context)
    {
        foreach (var row in InUse.Items(context).Concat(Archived.Items(context)))
        {
            await row.Value();
            if (!row.Success) return row.Error;
        }
        return null;
    }

    /// <summary>The default: the first in use, null when none is. Set on a copy, the one in use equal to the value moves to
    /// the front; one not in use (archived, foreign, or none) is refused.</summary>
    internal T? Default
    {
        get => InUse.Items().FirstOrDefault();
        set
        {
            if (Match(InUse, value) is not { } match) throw new global::app.error.AppException(Missing(value?.Name));
            if (ReferenceEquals(match, Default)) return;
            InUse = Of([match, .. InUse.Items().Where(each => !ReferenceEquals(each, match))]);
        }
    }

    /// <summary>The one named <paramref name="name"/>, whatever its case, in use or archived; null when there is
    /// none.</summary>
    internal T? Get(string name)
        => InUse.Items().Concat(Archived.Items())
            .FirstOrDefault(each => string.Equals(each.Name, name, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>The one this setting holds that is <paramref name="item"/>, in use or archived; null when it holds
    /// none.</summary>
    internal T? Get(T item) => Match(InUse, item) ?? Match(Archived, item);

    /// <summary>Whether <paramref name="item"/> is one in use.</summary>
    internal bool IsInUse(T item) => Match(InUse, item) != null;

    /// <summary>Whether <paramref name="item"/> is one of the archived.</summary>
    internal bool IsArchived(T item) => Match(Archived, item) != null;

    /// <summary>Whether this holds the very lists <paramref name="setting"/> does: a change makes new lists, never changes
    /// one, so a copy that does was not changed.</summary>
    internal bool IsUnchanged(@this<T> setting)
        => ReferenceEquals(InUse, setting.InUse) && ReferenceEquals(Archived, setting.Archived);

    /// <summary>Why <paramref name="item"/> can't be archived, null when it can: one not in use isn't there, the only one in
    /// use stays, and the default is archived only by <paramref name="force"/>, when the next one takes its
    /// place.</summary>
    internal global::app.error.@this? Objection(T item, bool force)
    {
        if (!IsInUse(item)) return Missing(item.Name);
        if (!InUse.Items().Skip(1).Any())
            return new global::app.error.ActionError(
                $"Cannot archive the only {Word} in use. Make another first.", "CannotArchiveDefault", 400);
        if (force || !item.Equals(Default)) return null;
        return new global::app.error.ActionError(
            $"Cannot archive the default {Word}. Set a different default first, or use force.", "CannotArchiveDefault", 400);
    }

    /// <summary>A new one in use, at the front when <paramref name="first"/> (the default), else at the end; the first in
    /// an empty list is the default either way. One whose name is taken, or that this setting holds already, is
    /// refused.</summary>
    internal global::app.error.@this? Add(T item, bool first)
    {
        if (Get(item.Name) != null || IsInUse(item) || IsArchived(item)) return Duplicate(item.Name);
        InUse = Of(first ? [item, .. InUse.Items()] : [.. InUse.Items(), item]);
        return null;
    }

    /// <summary>One in use, archived: no longer used for anything new, still the app's.</summary>
    internal global::app.error.@this? Archive(T item, bool force)
    {
        if (Objection(item, force) is { } objection) return objection;
        var match = Match(InUse, item)!;
        InUse = Of(InUse.Items().Where(each => !ReferenceEquals(each, match)));
        Archived = Of([.. Archived.Items(), match]);
        return null;
    }

    /// <summary>An archived one, in use again, last.</summary>
    internal global::app.error.@this? Unarchive(T item)
    {
        if (Match(Archived, item) is not { } match) return Missing(item.Name);
        Archived = Of(Archived.Items().Where(each => !ReferenceEquals(each, match)));
        InUse = Of([.. InUse.Items(), match]);
        return null;
    }

    /// <summary>One, in use or archived, under <paramref name="name"/>, in its place: a renamed copy of it, so the one the
    /// served setting holds keeps its name. A name taken is refused.</summary>
    internal global::app.error.@this? Rename(T item, string name)
    {
        if (Get(name) != null) return Duplicate(name);
        var inUse = Match(InUse, item);
        if ((inUse ?? Match(Archived, item)) is not { } match) return Missing(item.Name);
        var copy = match.Rename(name);
        if (inUse != null) InUse = Of(InUse.Items().Select(each => ReferenceEquals(each, match) ? copy : each));
        else Archived = Of(Archived.Items().Select(each => ReferenceEquals(each, match) ? copy : each));
        return null;
    }

    // the one this list holds that is the one asked, by its own equality; null when none is
    private static T? Match(global::app.type.item.list.@this<T> list, T? item)
        => item is null ? null : list.Items().FirstOrDefault(each => each.Equals(item));

    // a new list, the type this setting's lists hold; never a change to a list a served setting shares
    private global::app.type.item.list.@this<T> Of(System.Collections.Generic.IEnumerable<T> items) => new(items, InUse.Type);

    /// <summary>The answer for a name this setting holds nothing under.</summary>
    internal global::app.error.@this Missing(string? name)
        => new global::app.error.ActionError($"{Title} '{name}' not found", "NotFound", 404);

    /// <summary>The answer for a name one this setting holds already has.</summary>
    internal global::app.error.@this Duplicate(string name)
        => new global::app.error.ActionError($"{Title} '{name}' already exists", "DuplicateName", 409);

    /// <summary>The answer for the name of an archived one, asked for as the default.</summary>
    internal abstract global::app.error.@this Unusable(string name);

    // the word as a sentence starts with it
    private string Title => char.ToUpperInvariant(Word[0]) + Word[1..];
}
