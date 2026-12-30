namespace app.module.db.code.sqlite.write;

/// <summary>A new row: it answers the id it was given, empty when the SQL adds none (<c>insert or ignore</c>, and the row is
/// there), and a list the ids of its rows in their order.</summary>
internal class insert : @this
{
    internal insert() : this(new allow.insert()) { }

    protected insert(allow.@this allow) : base(allow) { }

    internal override bool IsNew => true;

    internal override Error? Refused(statement.@this statement) => statement.Has("id") ? null
        : new Error("The SQL of an insert names the new row's id: insert into users (id, name) values (@id, @name). "
            + "plang gives @id its value when the step says none.", "SqlIdMissing", 400);

    internal override object? Row(statement.@this statement, data.@this? id, int changed, statement.answer.@this? answer)
        => changed > 0 ? id?.Peek() : null;

    internal override object? List(List<object?> row) => row;
}
