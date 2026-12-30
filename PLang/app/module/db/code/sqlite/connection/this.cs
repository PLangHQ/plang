using table = global::app.type.table.@this;
using text = global::app.type.item.text.@this;

namespace app.module.db.code.sqlite.connection;

/// <summary>
/// One holder's connection to a SQLite database, from the pool until it is disposed. Each time one is taken it is a new
/// one, and disposed it does nothing more, whoever has what SQLite opened by then.
/// </summary>
public sealed class @this : IDisposable
{
    private readonly list.@this _pool;
    private readonly handle.@this _handle;

    /// <summary>For the one who takes it: <paramref name="handle"/> is its own until it is disposed.</summary>
    internal @this(list.@this pool, handle.@this handle)
    {
        _pool = pool;
        _handle = handle;
        handle.Hold(this);
    }

    /// <summary>
    /// Runs <paramref name="sql"/>, one statement, which may do what <paramref name="allow"/> names and nothing else, each
    /// <c>@name</c> in it the value <paramref name="value"/> has by that name. One that answers rows answers a table, whose
    /// rows are read as they are asked for; it stops when <paramref name="context"/>'s run does.
    /// </summary>
    public async Task<data.@this> Run(text sql, dict? value, allow.@this allow, actor.context.@this context)
    {
        fault.@this? fault;
        statement.@this? statement = null;
        statement.answer.@this? answer = null;
        try
        {
            (fault, statement) = await _pool.Prepare(this, _handle, sql.RawText!, allow, context.CancellationToken);
            if (statement != null)
            {
                await statement.Bind(value, context);
                (fault, answer) = await _pool.Start(this, _handle, statement, context);
            }
        }
        catch (global::app.error.AppException refused) { return context.Error(refused.Error); }
        catch (OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled()); }
        // an answer gives its statement back itself, once it is read
        finally { if (statement != null && answer == null) _handle.Give(statement); }
        if (fault != null)
        {
            // SQLite's own words may hold a row's values, so they are said in debug alone
            if (fault.Message != null) await (context.App.debug?.Write($"db: SQLite says: {fault.Message}", context) ?? Task.CompletedTask);
            return context.Error(fault.Error);
        }
        if (answer == null) return context.Ok();

        var table = new table(answer.Column, answer, context.App.type.list["table"]);
        return await table.Type.Create(table, context);
    }

    /// <summary>Back to the pool, once the rows it still owes are read; a second time does nothing.</summary>
    public void Dispose()
    {
        if (_handle.Release(this)) _pool.Add(_handle);
    }
}
