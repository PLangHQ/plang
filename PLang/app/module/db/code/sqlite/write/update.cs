namespace app.module.db.code.sqlite.write;

/// <summary>An update: one that changes no row stops the step, unless the step says that is fine
/// (<paramref name="isOptional"/>).</summary>
internal sealed class update(bool isOptional) : count(new allow.update())
{
    internal override object? Row(statement.@this statement, data.@this? id, int changed, statement.answer.@this? answer)
        => changed > 0 || isOptional ? base.Row(statement, id, changed, answer)
            : throw new global::app.error.AppException(new Error("No row was changed: the update found none. "
                + (statement.Unread ?? "A step that is fine with that says so: it is fine if no row changes."), "NoRowsAffected", 404));
}
