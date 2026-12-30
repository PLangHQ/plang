using table = global::app.type.table.@this;
using text = global::app.type.item.text.@this;

namespace app.module.db.code.sqlite.connection;

/// <summary>
/// One holder's connection to a SQLite database, from the pool until it is disposed. Each time one is taken it is a new
/// one, and disposed it does nothing more, whoever has what SQLite opened by then. A step that is done leaves the one its
/// rows are still read from with its goal (<see cref="Leave"/>), and it goes back with the last row, or with the goal.
/// </summary>
public sealed class @this : IDisposable
{
    private readonly list.@this _pool;
    private readonly handle.@this _handle;
    // whether its step is done with it, so that it is held for the rows alone
    private volatile bool _isLeft;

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
        var answer = await Run(sql, value, null, allow, context);
        return answer.Success && answer.Peek() is table table ? await table.Type.Create(table, context) : answer;
    }

    /// <summary>Runs <paramref name="sql"/>, whose <c>@id</c> is <paramref name="id"/> when a new row has one. A table it
    /// answers is nobody's value yet, so no event is told of it: an event's goal could ask for the place to write, which
    /// whoever runs this may have.</summary>
    internal async Task<data.@this> Run(text sql, dict? value, data.@this? id, allow.@this allow, actor.context.@this context)
    {
        fault.@this? fault;
        statement.@this? statement = null;
        statement.answer.@this? answer = null;
        try
        {
            (fault, statement) = await _pool.Prepare(this, _handle, sql.RawText!, allow, context.CancellationToken);
            if (statement != null)
            {
                await statement.Bind(value, id, context);
                (fault, answer) = await _pool.Start(this, _handle, statement, context);
            }
        }
        catch (global::app.error.AppException refused) { return context.Error(refused.Error); }
        catch (OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled()); }
        // an answer gives its statement back itself, once it is read
        finally { if (statement != null && answer == null) _handle.Give(statement); }
        if (fault != null) return await Failed(fault, context);
        return answer == null ? context.Ok() : context.Ok(new table(answer.Column, answer, context.App.type.list["table"]));
    }

    /// <summary>How many rows the last change on it changed.</summary>
    internal int Changed => _handle.Changed(this);

    /// <summary>What <paramref name="sql"/> would make under <paramref name="allow"/>; null when SQLite names nothing.</summary>
    internal allow.act.@this? Made(text sql, allow.@this allow) => _handle.Made(this, sql.RawText!, allow);

    // SQLite's own words may hold a row's values, so they are said in debug alone
    private async Task<data.@this> Failed(fault.@this fault, actor.context.@this context)
    {
        if (fault.Message != null) await (context.App.debug?.Write($"db: SQLite says: {fault.Message}", context) ?? Task.CompletedTask);
        return context.Error(fault.Error);
    }

    // ---- a transaction

    /// <summary>Whether it is in a transaction of <see cref="Write"/>'s, and so has the place to write.</summary>
    internal bool IsWriting { get; private set; }

    /// <summary>
    /// Does <paramref name="work"/> on this connection in one transaction, which has the database's place to write from its
    /// start to its end. All of it is saved when it works out, and nothing when it fails.
    /// </summary>
    internal async Task<data.@this> Write(Func<Task<data.@this>> work, actor.context.@this context)
    {
        try
        {
            await _pool.Turn(context.CancellationToken);
            try
            {
                if (await _pool.Begin(this, _handle, context) is { } fault) return await Failed(fault, context);
                IsWriting = true;
                var answer = await work();
                if (!answer.Success) return answer;
                return _handle.Save(this) is { } unsaved ? await Failed(unsaved, context) : answer;
            }
            finally
            {
                _handle.Undo(this);
                IsWriting = false;
                _pool.Turned();
            }
        }
        catch (OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled()); }
    }

    // ---- its rows

    /// <summary>Its step is done with it. When there are rows left it lies on <paramref name="frame"/>, which disposes it as
    /// it ends; with none left, or no frame that is running to lie on, it goes back now.</summary>
    internal void Leave(call.@this? frame)
    {
        _isLeft = true;
        if (frame is not { Ended: false } || !_handle.IsOpen)
        {
            Dispose();
            return;
        }
        // one that a step beside this one left there meanwhile goes back, as before any step
        frame.GetItem<@this>()?.Dispose();
        frame.SetItem(this);
    }

    /// <summary>The rows left are never read: nobody wants them.</summary>
    internal void Drop() => _handle.Drop(this);

    /// <summary>The next row of <paramref name="answer"/>; null when there are no more, and then it goes back.</summary>
    internal object?[]? Next(statement.answer.@this answer)
    {
        var row = _handle.Next(answer);
        if (row == null) Return();
        return row;
    }

    /// <summary>Back to the pool when it was held for its rows alone, and they are read.</summary>
    internal void Return()
    {
        if (_isLeft && !_handle.IsOpen) Dispose();
    }

    /// <summary>Back to the pool, once the rows it still owes are read; a second time does nothing.</summary>
    public void Dispose()
    {
        if (_handle.Release(this)) _pool.Add(_handle);
    }
}
