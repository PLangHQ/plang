namespace app.module.db.code.sqlite.write;

/// <summary>What an action that writes rows asks of the database: what its SQL may do, and what the step gets when a row is
/// written, and when all of them are.</summary>
internal abstract class @this(allow.@this allow)
{
    /// <summary>What its SQL may do.</summary>
    internal allow.@this Allow { get; } = allow;

    /// <summary>Whether each row it writes is a new one, which has to be given an id.</summary>
    internal virtual bool IsNew => false;

    /// <summary>Whether it looks for a row that is there already, and so needs something that is unique in the table to find it
    /// by.</summary>
    internal virtual bool IsSeeking => false;

    /// <summary>Why <paramref name="statement"/> isn't one it can answer from; null when it is.</summary>
    internal virtual Error? Refused(statement.@this statement) => null;

    /// <summary>What a row answers, now that <paramref name="statement"/> has run for it: it changed
    /// <paramref name="changed"/> rows, and gave <paramref name="answer"/>. <paramref name="id"/> is the one the row was given
    /// when it is new. What a step can't go on with is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
    internal abstract object? Row(statement.@this statement, object? id, int changed, statement.answer.@this? answer);

    /// <summary>What a whole list answers, when its rows answered <paramref name="row"/>.</summary>
    internal abstract object? List(List<object?> row);
}
