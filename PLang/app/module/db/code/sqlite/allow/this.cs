namespace app.module.db.code.sqlite.allow;

/// <summary>
/// What a statement may do: the short list an action goes to the database with. What the list doesn't name is refused, so
/// something SQLite learns later is refused too. Each action's list is a type of its own, and a record: a statement kept
/// under one list is used again only under an equal one, and two are equal when they are the same type and all that is in
/// them is equal.
/// </summary>
public abstract record @this
{
    /// <summary>The action whose list this is, as its refusal says it.</summary>
    public abstract string Name { get; }

    /// <summary>Whether a statement under this list may do <paramref name="act"/>.</summary>
    public abstract bool Allows(act.@this act);
}
