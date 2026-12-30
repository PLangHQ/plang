namespace app.module.db.code.sqlite.write;

/// <summary>A new row, or the one that is there already changed: it answers the id the row has, which the SQL itself
/// says.</summary>
internal sealed class upsert() : insert(new allow.upsert())
{
    internal override bool IsSeeking => true;

    internal override Error? Refused(statement.@this statement)
        => !statement.IsChanging
            ? new Error($"The SQL of an upsert changes the row that is there already, and this one doesn't: a replace takes the row out, and do nothing leaves it as it was.{Allow.Written}",
                "SqlRefused", 403)
            : statement.Has("id") && statement.Column is { Count: 1, Property: [{ Name: var name }] } && name.Equals("id", StringComparison.OrdinalIgnoreCase)
                ? null
                : new Error($"The SQL of an upsert names the row's id, and answers the one it has.{Allow.Written} plang gives @id its value when the step says none.",
                    "SqlIdMissing", 400);

    internal override object? Row(statement.@this statement, object? id, int changed, statement.answer.@this? answer)
        => answer?.MoveNext() == true ? ((object?[])answer.Current!)[0] : null;
}
