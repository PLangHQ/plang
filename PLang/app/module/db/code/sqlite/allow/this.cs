namespace app.module.db.code.sqlite.allow;

/// <summary>
/// What a statement may do: the short list an action goes to the database with. What the list doesn't name is refused, so
/// something SQLite learns later is refused too. Each action's list is a type of its own, and a record: a statement kept
/// under one list is used again only under an equal one, and two are equal when they are the same type and all that is in
/// them is equal. The table of what Setup has run is refused to every list but plang's own, whatever the list names.
/// <para>What a statement is, is told by the first thing it does beside reading: what a foreign key does along with it
/// comes after.</para>
/// </summary>
public abstract record @this
{
    /// <summary>The action whose list this is, as its refusal says it.</summary>
    public abstract string Name { get; }

    /// <summary>How its SQL is written, a sentence its refusals end with; empty where the refusal says enough.</summary>
    internal virtual string Written => "";

    /// <summary>Whether it is what plang itself does with a database, and no action's.</summary>
    internal virtual bool IsPlang => false;

    /// <summary>Whether a statement under this list may do <paramref name="act"/>, when <paramref name="first"/> is the first
    /// thing it did beside reading: null when it has only read, <paramref name="act"/> itself when this is it.</summary>
    public bool Allows(act.@this act, act.@this? first) => (IsPlang || !act.IsMark) && Names(act, first);

    /// <summary>Whether the list names <paramref name="act"/>, in a statement that did <paramref name="first"/> first.</summary>
    protected abstract bool Names(act.@this act, act.@this? first);

    /// <summary>Whether a statement is what the action is for, by the first thing it does beside reading; null when it only
    /// reads, or only explains.</summary>
    internal virtual bool Takes(act.@this? first) => true;
}
