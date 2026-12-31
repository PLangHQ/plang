namespace app.module.db.code.sqlite.connection;

using table = global::app.type.table.@this;
using text = global::app.type.item.text.@this;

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
        Level = handle.Hold(this);
    }

    /// <summary>How many transactions, each in the one before, SQLite was in as this one took it: those are somebody else's,
    /// who lent it.</summary>
    internal int Level { get; }

    /// <summary>
    /// Runs <paramref name="sql"/>, one statement, which may do what <paramref name="allow"/> names and nothing else, each
    /// <c>@name</c> in it the value <paramref name="value"/> has by that name. One that answers rows answers a table, whose
    /// rows are read as they are asked for; it stops when <paramref name="context"/>'s run does.
    /// </summary>
    public Task<data.@this> Run(text sql, dict? value, allow.@this allow, actor.context.@this context) => Run(sql, value, allow, null, context);

    /// <summary>The same, for a step an event on a table may be for: with a <paramref name="hook"/> it is only run as that one looked
    /// at it.</summary>
    internal async Task<data.@this> Run(text sql, dict? value, allow.@this allow, hook.@this? hook, actor.context.@this context)
    {
        var answer = await Do(sql, value, allow, hook, context);
        return answer.Success && answer.Peek() is table table ? await table.Type.Create(table, context) : answer;
    }

    /// <summary>What <paramref name="sql"/> does under <paramref name="allow"/> to the tables that <paramref name="event"/> has, for
    /// the hook that the statement is then run with. Null with what stopped it. Nothing is run.</summary>
    internal async Task<(hook.@this? Hook, data.@this? Failed)> Look(text sql, allow.@this allow, global::app.module.db.@event.@this @event,
        actor.context.@this context)
    {
        statement.@this? statement = null;
        try
        {
            var schema = new schema.@this(this, context);
            var type = context.App.type.list;
            var hook = new hook.@this(await schema.Version(), type);
            (var fault, statement) = await _pool.Prepare(this, _handle, sql.RawText!, allow, hook, context.CancellationToken);
            if (statement == null) return (null, await Failed(fault!, context));
            hook.Act = statement.Act!;
            // one that only explains does nothing of what it was asked about
            if (statement.IsExplaining) return (hook, null);
            foreach (var name in statement.Act!.Where(act => act.IsTouching).Select(act => act.First!).Distinct(StringComparer.OrdinalIgnoreCase).Where(@event.Has))
            {
                if (!statement.Table.TryGetValue(name, out var table))
                {
                    var its = await schema.Table(name);
                    statement.Table[name] = table = (its, new(its, type));
                }
                hook.Add(new(table.Table, table.Column, statement.Touch(table.Table)));
            }
            return (hook, null);
        }
        catch (global::app.error.AppException refused) { return (null, context.Error(refused.Error)); }
        catch (OperationCanceledException) { return (null, context.Error(global::app.error.GoalError.Cancelled())); }
        finally { if (statement != null) _handle.Give(statement); }
    }

    /// <summary>Does <paramref name="sql"/> for plang, as <see cref="Run(text, dict?, allow.@this, actor.context.@this)"/>
    /// runs it. A table it answers is nobody's value yet, so no event is told of it: an event's goal could ask for the place
    /// to write, which whoever asks this may have.</summary>
    internal Task<data.@this> Do(text sql, dict? value, allow.@this allow, actor.context.@this context) => Do(sql, value, allow, null, context);

    private async Task<data.@this> Do(text sql, dict? value, allow.@this allow, hook.@this? hook, actor.context.@this context)
    {
        fault.@this? fault;
        statement.@this? statement = null;
        statement.answer.@this? answer = null;
        try
        {
            (fault, statement) = await _pool.Prepare(this, _handle, sql.RawText!, allow, hook, context.CancellationToken);
            if (statement != null)
            {
                await statement.Bind(value, context);
                (fault, answer) = await _pool.Start(this, _handle, statement, hook, context);
            }
        }
        catch (global::app.error.AppException refused) { return context.Error(refused.Error); }
        catch (OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled()); }
        // an answer gives its statement back itself, once it is read
        finally { if (statement != null && answer == null) _handle.Give(statement); }
        if (fault != null) return await Failed(fault, context);
        return answer == null ? context.Ok() : context.Ok(new table(answer.Column, answer, context.App.type.list["table"]));
    }

    /// <summary>
    /// Runs <paramref name="sql"/> once for each of <paramref name="rows"/>, and answers what <paramref name="write"/> makes
    /// of it. It is prepared once, given what is the same for every row once, and then each row its own. The first row that
    /// fails ends it, and the error says which it was; the ones before it are written, so a list is run in a transaction. So is
    /// one that looks for the row that is there: it may find another's by the id plang gave its own, and has changed it by the
    /// time that is known. A <paramref name="hook"/> is told of the rows of them all.
    /// </summary>
    internal async Task<data.@this> Run(text sql, row.list.@this rows, write.@this write, hook.@this? hook, actor.context.@this context)
    {
        fault.@this? fault;
        statement.@this? statement = null;
        data.@this? row = null;
        var place = 0;
        try
        {
            (fault, statement) = await _pool.Prepare(this, _handle, sql.RawText!, write.Allow, hook, context.CancellationToken);
            if (statement == null) return await Failed(fault!, context);
            if (write.Refused(statement) is { } refused) return context.Error(refused);
            statement.IsRepeated = true;
            await statement.Bind(rows, write.IsNew, context);
            List<object?> result = [];
            foreach (var each in rows)
            {
                (row, place) = (each, place + 1);
                // one that isn't read yet is what it holds
                if (each != null) await each.Value();
                if (each?.Error is { } unread) throw new global::app.error.AppException(unread);
                var id = write.IsNew ? await rows.Id(each, context) : null;
                // plang's own number holds no secret and no variable, so it isn't judged as what a row brings is
                long? snowflake = write.IsNew && id == null ? _handle.id.Next() : null;
                await statement.Bind(rows, each, id, snowflake, context);
                // a run that is stopped starts no more of them
                (fault, var answer) = await _pool.Start(this, _handle, statement, hook, context);
                if (fault != null) return context.Error(await rows.Stopped((await Failed(fault, context)).Error!, each, place, context));
                result.Add(write.Row(statement, id?.Peek() ?? (object?)snowflake, _handle.Changed(this), answer));
                // the row that was there has the id plang gave a new one: it is another's, and not the one the step means
                if (snowflake is { } number && write.IsSeeking && _handle.IsFound(this) && $"{result[^1]}" == $"{number}")
                    throw new global::app.error.AppException(new fault.@this(SQLitePCL.raw.SQLITE_CONSTRAINT_PRIMARYKEY, null).Error);
                _handle.Give(statement);
            }
            return context.Ok(rows.IsList ? write.List(result) : result[0]);
        }
        catch (global::app.error.AppException refused) { return context.Error(await rows.Stopped(refused.Error, row, place, context)); }
        catch (OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled()); }
        finally
        {
            if (statement != null)
            {
                statement.IsRepeated = false;
                _handle.Give(statement);
            }
        }
    }

    /// <summary>What <paramref name="sql"/> would make or drop under <paramref name="allow"/>; null when SQLite names
    /// nothing.</summary>
    internal allow.act.@this? Named(text sql, allow.@this allow) => _handle.Named(this, sql.RawText!, allow);

    /// <summary><paramref name="sql"/> prepared under <paramref name="allow"/> to be looked at, never run; it says everything it
    /// would do. Null with what stopped it.</summary>
    internal statement.@this? Look(text sql, allow.@this allow, out fault.@this? fault) => _handle.Look(this, sql.RawText!, allow, out fault);

    // SQLite's own words may hold a row's values, so they are said in debug alone
    private async Task<data.@this> Failed(fault.@this fault, actor.context.@this context)
    {
        if (fault.Message != null) await (context.App.debug?.Write($"db: SQLite says: {fault.Message}", context) ?? Task.CompletedTask);
        return context.Error(fault.Error);
    }

    /// <summary>Why nothing is saved through it: the file it has open isn't the one at its name any more. Null when it is.</summary>
    internal fault.@this? Lost => _pool.Lost;

    // ---- a transaction

    /// <summary>Whether it is in a transaction of <see cref="Write"/>'s, and so has the place to write.</summary>
    internal bool IsWriting { get; private set; }

    /// <summary>
    /// Does <paramref name="work"/> on this connection in one transaction, which has the database's place to write from its
    /// start to its end. All of it is saved when it works out, and nothing when it fails.
    /// </summary>
    internal Task<data.@this> Write(Func<Task<data.@this>> work, actor.context.@this context) => Write(work, true, context);

    /// <summary>Does <paramref name="work"/> as <see cref="Write(Func{Task{data.@this}}, actor.context.@this)"/> does, and undoes
    /// all of it, however it worked out.</summary>
    internal Task<data.@this> Undone(Func<Task<data.@this>> work, actor.context.@this context) => Write(work, false, context);

    private async Task<data.@this> Write(Func<Task<data.@this>> work, bool isSaved, actor.context.@this context)
    {
        try
        {
            try { await _pool.Turn(context.CancellationToken); }
            catch (global::app.error.AppException busy) { return context.Error(busy.Error); }
            try
            {
                if (await _pool.Begin(this, _handle, context) is { } fault) return await Failed(fault, context);
                IsWriting = true;
                var answer = await work();
                if (!answer.Success || !isSaved) return answer;
                return (Lost ?? _handle.Save(this)) is { } unsaved ? await Failed(unsaved, context) : answer;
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

    /// <summary>Does <paramref name="work"/> with a pool that lends this connection, transaction and all, to each who takes one
    /// there; it is this one's again when the work is done and everybody has given it back. Somebody who doesn't in time fails
    /// it, since what they write isn't all there.</summary>
    internal async Task<data.@this> Lend(Func<list.@this, Task<data.@this>> work, actor.context.@this context)
    {
        var pool = new list.@this(_pool, _handle);
        var isBack = false;
        data.@this answer;
        try { answer = await work(pool); }
        finally
        {
            isBack = await pool.Back(context);
            _handle.Hold(this);
        }
        return isBack || !answer.Success ? answer
            : context.Error(new Error("The setup of the database is undone: a step it started is still writing, and wasn't done in time.", "DatabaseBusy", 503));
    }

    /// <summary>Does <paramref name="work"/> with no row held to its foreign keys: SQLite would take the rows of other tables
    /// out, or empty them, along with a table that is dropped. They are held again when this goes back, however the work ended,
    /// also in the transaction of a setup that goes on.</summary>
    internal async Task<data.@this> Unkeyed(Func<Task<data.@this>> work, actor.context.@this context)
        => _handle.Unkey(this) is { } fault ? await Failed(fault, context) : await work();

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
