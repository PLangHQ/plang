namespace app.module.db.code.sqlite.write;

/// <summary>A new row, or the one that is there already changed: it answers the id the row has, which the SQL itself
/// says.</summary>
internal sealed class upsert() : insert(new allow.upsert())
{
    internal override Error? Refused(statement.@this statement)
        => statement.Has("id") && statement.Column is { Count: 1, Property: [{ Name: var name }] } && name.Equals("id", StringComparison.OrdinalIgnoreCase)
            ? null
            : new Error("The SQL of an upsert names the row's id, and answers the one it has: insert into users (id, email, name) values (@id, @email, @name) "
                + "on conflict do update set email=excluded.email, name=excluded.name returning id. plang gives @id its value when the step says none.",
                "SqlIdMissing", 400);

    internal override object? Row(statement.@this statement, data.@this? id, int changed, statement.answer.@this? answer)
        => answer?.MoveNext() == true ? ((object?[])answer.Current!)[0] : null;
}
