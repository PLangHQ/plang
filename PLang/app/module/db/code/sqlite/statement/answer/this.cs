using System.Collections;

namespace app.module.db.code.sqlite.statement.answer;

/// <summary>
/// The rows a statement answers, each read as it is asked for. Rows its connection had to read before anybody asked (it
/// was about to do something else, or went back) wait here. An error on the way comes after the rows that were read before
/// it, and is thrown every time it is come to. A run that is stopped between two rows stops whoever asks, and the rows go
/// on when they are asked for again. One asker at a time; its connection may read ahead beside it.
/// </summary>
internal sealed class @this : IEnumerator<object?>
{
    private readonly connection.@this _connection;
    private readonly connection.handle.@this _handle;
    private readonly statement.@this _statement;
    private readonly actor.context.@this _context;
    // the rows read ahead: the first, read as the statement starts, and those after it; the connection's to touch while the
    // answer is open, its asker's after
    private object?[]? _first;
    private Queue<object?[]>? _ahead;
    private Error? _error;
    // whether SQLite has no more to give: every row is read, or an error ended it
    private volatile bool _isDone;
    private object?[]? _current;

    /// <summary>The answer of <paramref name="statement"/>, which <paramref name="handle"/>, now
    /// <paramref name="connection"/>'s, runs for <paramref name="context"/>.</summary>
    internal @this(connection.@this connection, connection.handle.@this handle, statement.@this statement, actor.context.@this context)
    {
        _connection = connection;
        _handle = handle;
        _statement = statement;
        _context = context;
        Column = statement.Column.Property;
    }

    /// <summary>The columns every row has.</summary>
    internal global::app.type.table.column.list.@this Column { get; private set; }

    /// <summary>What stops whoever reads it: the run that asked for it, as it is now.</summary>
    internal CancellationToken Stop => _context.CancellationToken;

    public object? Current => _current;

    public bool MoveNext()
    {
        // done, no connection is asked: another may be using it
        _current = _isDone ? Ahead() : _connection.Next(this);
        if (_current == null && _error != null) throw new global::app.error.AppException(_error);
        return _current != null;
    }

    // the first of the rows read ahead, taken; null when there are none
    private object?[]? Ahead()
    {
        if (_first is { } first)
        {
            _first = null;
            return first;
        }
        if (_ahead?.TryDequeue(out var row) != true) return null;
        Size -= Bytes(row!);
        return row;
    }

    // about how many bytes `row` takes, each of its values an object
    private long Bytes(object?[] row)
    {
        const int Each = 24;
        long size = Each;
        foreach (var value in row) size += 8 + value switch { null => 0, string text => Each + 2L * text.Length, byte[] bytes => Each + bytes.LongLength, _ => Each };
        return size;
    }

    // ---- its connection's, under the connection's lock

    /// <summary>About how many bytes the rows read ahead take, but for the first.</summary>
    internal long Size { get; private set; }

    /// <summary>The next row: one read ahead, else read now; null when there are no more.</summary>
    internal object?[]? Next()
    {
        if (Ahead() is { } row) return row;
        if (_isDone) return null;
        if (Stop.IsCancellationRequested) throw new global::app.error.AppException(global::app.error.GoalError.Cancelled());
        return Read(Stop, long.MaxValue);
    }

    /// <summary>One more row read ahead, whether its run is stopped or not, until <paramref name="until"/>; false when there
    /// are no more.</summary>
    internal bool Fill(long until)
    {
        if (_isDone || Read(CancellationToken.None, until) is not { } row) return false;
        (_ahead ??= new()).Enqueue(row);
        Size += Bytes(row);
        return true;
    }

    /// <summary>The first row read ahead. What stopped it is the answer: nobody has the rows yet.</summary>
    internal connection.fault.@this? Start()
    {
        var isRow = _handle.Step(_statement, Stop, long.MaxValue, out var fault);
        if (fault != null) return fault;
        try
        {
            _statement.Look();
            Column = _statement.Column.Property;
            if (isRow)
            {
                _first = _statement.Row();
                _handle.Open(_statement, this);
            }
            else End(null);
            return null;
        }
        catch (Exception unread) { return new(Error.FromException(unread)); }
    }

    private object?[]? Read(CancellationToken stop, long until)
    {
        try
        {
            if (_handle.Step(_statement, stop, until, out var fault)) return _statement.Row();
            End(fault?.Error);
        }
        catch (Exception unread)
        {
            End(Error.FromException(unread));
        }
        return null;
    }

    /// <summary>It is at its end, or <paramref name="error"/> ended it before: its statement is free.</summary>
    internal void End(Error? error)
    {
        _error = error;
        _handle.End(_statement);
        _isDone = true;
    }

    /// <summary>What ended it before its last row; null when nothing did.</summary>
    internal Error? Failed => _error;

    /// <summary>Lets go of nothing: its statement goes back when the last row is read, whoever reads it.</summary>
    public void Dispose() { }

    object? IEnumerator.Current => Current;

    /// <summary>A database's answer is read once.</summary>
    public void Reset() => throw new NotSupportedException();
}
