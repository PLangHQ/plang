namespace app.module.db.code.sqlite.write;

/// <summary>A change to rows: it answers how many it changed. The ones a foreign key changed along with them aren't
/// counted.</summary>
internal class count(allow.@this allow) : @this(allow)
{
    internal override object? Row(statement.@this statement, data.@this? id, int changed, statement.answer.@this? answer) => (long)changed;

    internal override object? List(List<object?> row) => row.Sum(each => (long)each!);
}
