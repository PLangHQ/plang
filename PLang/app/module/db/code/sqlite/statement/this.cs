using System.Globalization;
using System.Text.Json;
using SQLitePCL;

namespace app.module.db.code.sqlite.statement;

/// <summary>
/// One statement SQLite has prepared, under one list, and kept to be run again. Between runs it holds no value, and no view
/// of the database. The connection it is prepared on runs it, and nothing here runs it.
/// </summary>
internal sealed class @this
{
    // SQLite's number (SQLITE_STMTSTATUS_REPREPARE) for how many times it has prepared a statement again by itself
    private const int PreparedAgain = 5;

    private readonly global::app.type.list.@this _type;
    // its parameters' names, without the @, in SQLite's order
    private readonly string[] _name;
    // how many times SQLite had prepared it again when its columns were read
    private int _prepared;

    // how many times it reads the values of a list, and which of its parameters hold one now
    private readonly int _listed;
    private bool[]? _isList;

    // whether a list given to it can be what a column is to hold; else its values have to be read
    private readonly bool _isListHeld;

    /// <summary><paramref name="handle"/>, prepared from <paramref name="sql"/> under <paramref name="allow"/>. The first
    /// thing it does beside reading is <paramref name="first"/>, null when it only reads, and it reads the values of a list
    /// <paramref name="listed"/> times.</summary>
    internal @this(sqlite3_stmt handle, string sql, allow.@this allow, allow.act.@this? first, int listed, global::app.type.list.@this type)
    {
        Handle = handle;
        Sql = sql;
        Allow = allow;
        _listed = listed;
        _isListHeld = first is { Code: not raw.SQLITE_DELETE };
        _type = type;
        Column = new(handle, type);
        IsReading = Column.Count > 0 && raw.sqlite3_stmt_readonly(handle) != 0;
        _name = new string[raw.sqlite3_bind_parameter_count(handle)];
        for (var i = 0; i < _name.Length; i++)
            _name[i] = raw.sqlite3_bind_parameter_name(handle, i + 1).utf8_to_string() is ['@', .. var name] ? name
                : throw new global::app.error.AppException(new Error(
                    "A value in the SQL is written as @ and its name (@id), so that each has its own: no ?, :id or $id.", "SqlInvalid", 400));
    }

    /// <summary>SQLite's own.</summary>
    internal sqlite3_stmt Handle { get; }

    internal string Sql { get; }

    /// <summary>What it may do, whoever runs it.</summary>
    internal allow.@this Allow { get; }

    /// <summary>What it answers a row of; none for one that answers no rows.</summary>
    internal column.list.@this Column { get; private set; }

    /// <summary>Whether it only reads rows. Anything else (a change, the start and the end of a transaction) may change
    /// what is read, or end it.</summary>
    internal bool IsReading { get; }

    /// <summary>Whether it changes the row that is there already when it can't add its own.</summary>
    internal bool IsChanging { get; init; }

    // ---- what it does

    /// <summary>All it does, as SQLite asked about it; null when nobody was to know.</summary>
    internal IReadOnlyList<allow.act.@this>? Act { get; init; }

    /// <summary>Whether it only explains, and does nothing of <see cref="Act"/>.</summary>
    internal bool IsExplaining { get; init; }

    /// <summary>What it does to <paramref name="table"/>; <paramref name="insert"/> is the columns it names there for a row of its
    /// own, every one when they aren't said. A trigger's insert says no column, so it is every one.</summary>
    internal global::app.module.db.touch.table.@this Touch(global::app.module.db.schema.table.@this table, List<string>? insert = null)
    {
        var its = Act!.Where(act => act.Is(table)).ToLookup(act => act.Code, act => act.Second);
        var every = table.Column.Select(column => column.Name).ToList();
        return new(table)
        {
            // a read that names no column counts the rows
            Read = its.Contains(raw.SQLITE_READ) ? Column(raw.SQLITE_READ) : null,
            Insert = its.Contains(raw.SQLITE_INSERT) ? insert ?? every : null,
            Update = its.Contains(raw.SQLITE_UPDATE) ? Column(raw.SQLITE_UPDATE) : null,
            Delete = its.Contains(raw.SQLITE_DELETE) ? every : null,
            // the values of a list are read by a select too, which is none of a table's
            IsSelected = its.Contains(raw.SQLITE_READ) && (IsReading || Act!.Count(act => act.Code == raw.SQLITE_SELECT) > _listed),
        };

        List<string> Column(int code) => [.. its[code].Where(name => !string.IsNullOrEmpty(name)).Select(name => Written(name!)).Distinct(StringComparer.OrdinalIgnoreCase)];

        // The column SQLite calls `name`: for the number it knows a row by it says ROWID, also where a column is that number.
        string Written(string name) => name == "ROWID" && !every.Contains(name, StringComparer.OrdinalIgnoreCase)
            ? table.Column.FirstOrDefault(column => column.IsRowid)?.Name ?? name : name;
    }

    // ---- for a step that an event on a table may be for

    /// <summary>Whether SQLite tells of each row it writes: it was prepared for that.</summary>
    internal bool IsTold { get; init; }

    /// <summary>What the database's tables were at when it was prepared, with <see cref="Act"/>.</summary>
    internal string? Version { get; init; }

    /// <summary>The table <paramref name="name"/>, which it touches and an event is on, and the columns its rows are read by.
    /// <paramref name="schema"/> is asked for it once.</summary>
    internal async ValueTask<(global::app.module.db.schema.table.@this Table, column.list.@this Column)> Table(string name, schema.@this schema)
    {
        _table ??= new(StringComparer.OrdinalIgnoreCase);
        if (_table.TryGetValue(name, out var kept)) return kept;
        var table = await schema.Table(name);
        return _table[name] = (table, new(table, _type));
    }
    private Dictionary<string, (global::app.module.db.schema.table.@this Table, column.list.@this Column)>? _table;

    /// <summary>The names of its values, without the <c>@</c>, in SQLite's order.</summary>
    internal IReadOnlyList<string> Name => _name;

    /// <summary>Whether it is kept when its run is done.</summary>
    internal bool IsKept { get; set; }

    /// <summary>Whether it is run again for the next row, and so keeps what it was given till then.</summary>
    internal bool IsRepeated { get; set; }

    // its rows, held by whoever has the table alone: made once for the statement, empty while no answer is open
    private readonly WeakReference<answer.@this?> _answer = new(null);

    /// <summary>Its rows, while they are being read; null when there are none, or nobody has them any more.</summary>
    internal answer.@this? Answer
    {
        get => _answer.TryGetTarget(out var answer) ? answer : null;
        set => _answer.SetTarget(value);
    }

    /// <summary>The columns again, when SQLite has prepared it again since they were read: a table it reads has changed.
    /// SQLite does so as it takes the first step.</summary>
    internal void Look()
    {
        var prepared = raw.sqlite3_stmt_status(Handle, PreparedAgain, 0);
        if (prepared == _prepared) return;
        Column = new(Handle, _type);
        _prepared = prepared;
    }

    /// <summary>The row it stands on.</summary>
    internal object?[] Row() => Column.Row(_cell ??= new cell.statement(Handle));

    // what its values are read from; none until it has stood on a row
    private cell.@this? _cell;

    /// <summary>Its run is done: it is as it was before, no value held and no row stood on; closed when it isn't kept. One
    /// that is run again for the next row holds its values.</summary>
    internal void Give()
    {
        raw.sqlite3_reset(Handle);
        Answer = null;
        if (IsRepeated) return;
        raw.sqlite3_clear_bindings(Handle);
        if (_isList != null) Array.Clear(_isList);
        if (!IsKept) Close();
    }

    /// <summary>Gone for good.</summary>
    internal void Close() => raw.sqlite3_finalize(Handle);

    /// <summary>Whether its SQL names a value <paramref name="name"/>.</summary>
    internal bool Has(string name) => _name.Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Gives each <c>@name</c> its value from <paramref name="value"/>, as a value and never as SQL. One that has no
    /// value stops it, and so does a list that isn't read.</summary>
    internal async ValueTask Bind(dict? value, actor.context.@this context)
    {
        for (var i = 0; i < _name.Length; i++) await Bind(i, value, context);
        Read();
    }

    /// <summary>Gives each <c>@name</c> that is the same for every one of <paramref name="rows"/> its value: all but the ones
    /// a row has a field for, and <c>@id</c> when each row is new (<paramref name="isNew"/>). A field for a name the SQL
    /// doesn't have stops it: every row would be written without it.</summary>
    internal async ValueTask Bind(row.list.@this rows, bool isNew, actor.context.@this context)
    {
        if (rows.Name.FirstOrDefault(each => !Has(each)) is { } name)
            throw new global::app.error.AppException(new Error(
                $"Field has {name}, and the SQL has no @{name}, so it would not be written. Name @{name} in the SQL, or leave it out of Field.", "FieldUnread", 400));
        for (var i = 0; i < _name.Length; i++)
            if (!rows.Has(_name[i]) && !(isNew && IsId(_name[i]))) await Bind(i, rows.Value, context);
    }

    /// <summary>Gives each <c>@name</c> that <paramref name="row"/>, one of <paramref name="rows"/>, has a field for its value
    /// there, and <c>@id</c>, when the row is new, the <paramref name="id"/> it brings or else the
    /// <paramref name="snowflake"/> plang gives it. A list that isn't read stops it.</summary>
    internal async ValueTask Bind(row.list.@this rows, global::app.data.@this? row, global::app.data.@this? id, long? snowflake,
        actor.context.@this context)
    {
        for (var i = 0; i < _name.Length; i++)
        {
            var name = _name[i];
            if (id != null && IsId(name)) Bound(i, await Bind(i + 1, id, context));
            else if (snowflake is { } number && IsId(name)) Bound(i, raw.sqlite3_bind_int64(Handle, i + 1, number));
            else if (rows.Has(name))
            {
                // the row before may have had a list there
                if (_isList != null) _isList[i] = false;
                var field = await rows.Field(name, row!, context);
                Bound(i, field.IsInitialized ? await Bind(i + 1, field, context) : raw.sqlite3_bind_null(Handle, i + 1));
            }
        }
        Read();
    }

    // Gives the name at `i` the value it has in `value`. One held as C# has it is given as it is; any other is asked for it.
    private async ValueTask Bind(int i, dict? value, actor.context.@this context)
    {
        var name = _name[i];
        if (value?.Has(name) != true)
            throw new global::app.error.AppException(new Error($"The SQL has @{name}, and no value is given for it.", "SqlValueMissing", 400));
        Bound(i, Bind(i + 1, value.Stored(name)) ?? await Bind(i + 1, value.Get(name, context)!, context));
    }

    // Goes on when SQLite took the value of the name at `i`, by the `code` it answered.
    private void Bound(int i, int code)
    {
        if (code == raw.SQLITE_OK) return;
        throw new global::app.error.AppException(code == raw.SQLITE_TOOBIG
            ? new Error($"The value of @{_name[i]} is longer than the database takes.", "SqlTooLong", 413)
            : new connection.fault.@this(code, null).Error);
    }

    // SQLite's answer to the value `data` holds, judged once, as what leaves the program is: a secret the step names goes
    // as its characters, and one inside something bigger stops the step. A list goes as its json, and what else the
    // database has no form for (a dict) as its text.
    private async ValueTask<int> Bind(int at, global::app.data.@this data, actor.context.@this context)
    {
        try
        {
            var (judged, view) = await View.Send.Judge(data, context);
            if (await view.Secret(judged, context) is { } secret) return Text(at, secret);
            var item = await judged.Value();
            if (judged.Error is { } failed) throw new global::app.error.AppException(failed);
            if (item is null or { IsNull: true }) return raw.sqlite3_bind_null(Handle, at);
            if (item.IsSequence) return await List(at, item, view, context);
            if (await IsClosed(item, context)) throw Closed(at);
            return Bind(at, Form(item)) ?? Text(at, await Text(at, item, judged, view, context));
        }
        catch (global::app.type.item.sensitive.InsideException secret) { throw View.Send.Inside(secret, data.Name); }
    }

    // `item` as C# has it, the bytes of one that is bytes with a type (an image); any other as it is.
    private object? Form(global::app.type.item.@this item) => item.IsLeaf ? item.Clr<object>() : item.RawBytes ?? (object)item;

    // What `item`, held in `data`, says as text. One with no text of its own (an encryption key) says the name of its class,
    // which is no value: it is refused.
    private async ValueTask<string> Text(int at, global::app.type.item.@this item, global::app.data.@this data, View view,
        actor.context.@this context)
    {
        var text = await view.Text(data, context) ?? "";
        return text != item.GetType().ToString() ? text : throw Refused($"is of the type {item.Type.Name}, which a database has no form for", at);
    }

    // Whether `item` is a value `encrypt` closed, or has one in it. `decrypt` opens it as the value it is, and a column gives
    // back only its characters.
    private async ValueTask<bool> IsClosed(global::app.type.item.@this item, actor.context.@this context)
    {
        if (item is global::app.module.crypto.type.encryption.@this) return true;
        if (item.IsLeaf) return false;
        foreach (var row in item.Rows(context) ?? [])
        {
            var value = await row.Value();
            if (row.Error is { } failed) throw new global::app.error.AppException(failed);
            if (value != null && await IsClosed(value, context)) return true;
        }
        return false;
    }

    private global::app.error.AppException Closed(int at)
        => Refused("is encrypted, or has an encrypted value in it, and `decrypt` can't open what a database gives back. "
            + "Decrypt it before this step, or save it in a .plang file", at);

    private bool IsId(string name) => string.Equals(name, "id", StringComparison.OrdinalIgnoreCase);

    // ---- a list

    /// <summary>What is wrong when it holds more lists than it reads the values of: SQL that only compares with a list finds
    /// nothing and says nothing. Null when it reads as many.</summary>
    internal string? Unread
    {
        get
        {
            if (_isList == null) return null;
            var list = _name.Where((_, i) => _isList[i]).ToList();
            if (list.Count <= _listed) return null;
            var words = list.Count == 1 ? $"@{list[0]} is a list, and the SQL doesn't read what is in it"
                : $"@{string.Join(" and @", list)} are lists, and the SQL reads what is in {(_listed == 0 ? "none" : _listed)} of them";
            return $"{words}. It is read as: where id in (select value from json_each(@{list[^1]})).";
        }
    }

    // Goes on when every list it holds is read. One can be what a column is to hold, where a row gets values.
    private void Read()
    {
        if (!_isListHeld && Unread is { } unread) throw new global::app.error.AppException(new Error(unread, "SqlListUnread", 400));
    }

    // SQLite's answer to `list`, one value however long it is: its json, each value in it written as its column holds it.
    private async ValueTask<int> List(int at, global::app.type.item.@this list, View view, actor.context.@this context)
    {
        (_isList ??= new bool[_name.Length])[at - 1] = true;
        await view.Look(list, context);
        var json = new System.Buffers.ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(json, new JsonWriterOptions
               { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, SkipValidation = true }))
            await Write(writer, at, list, view, context);
        return raw.sqlite3_bind_text(Handle, at, json.WrittenSpan);
    }

    private async ValueTask Write(Utf8JsonWriter writer, int at, global::app.type.item.@this list, View view, actor.context.@this context)
    {
        writer.WriteStartArray();
        foreach (var row in list.Rows(context)!)
        {
            var item = await row.Value();
            if (row.Error is { } failed) throw new global::app.error.AppException(failed);
            if (item is null or { IsNull: true }) writer.WriteNullValue();
            else if (item.IsSequence) await Write(writer, at, item, view, context);
            else if (await IsClosed(item, context)) throw Closed(at);
            else if (Write(writer, at, Form(item))) { }
            else if (item.Rows(context) != null) writer.WriteRawValue(await view.Text(row, context) ?? "null", skipInputValidation: true);
            else writer.WriteStringValue(await Text(at, item, row, view, context));
        }
        writer.WriteEndArray();
    }

    // `value`, in the list given at `at`, as a column holds it; false when it isn't one SQLite has a form for.
    private bool Write(Utf8JsonWriter writer, int at, object? value)
    {
        switch (value)
        {
            case null: writer.WriteNullValue(); return true;
            case string text: writer.WriteStringValue(text); return true;
            case bool yes: writer.WriteBooleanValue(yes); return true;
            case long number: writer.WriteNumberValue(number); return true;
            case int or short or sbyte or byte or ushort or uint: writer.WriteNumberValue(Convert.ToInt64(value, CultureInfo.InvariantCulture)); return true;
            case ulong number: writer.WriteNumberValue(Whole(number, at)); return true;
            case Int128 number: writer.WriteNumberValue(Whole(number, at)); return true;
            case UInt128 number: writer.WriteNumberValue(Whole(number, at)); return true;
            case System.Numerics.BigInteger number: writer.WriteNumberValue(Whole(number, at)); return true;
            case decimal number: writer.WriteNumberValue(number); return true;
            case double or float or Half:
                var fraction = value is Half half ? (double)half : Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (!double.IsFinite(fraction)) throw Refused("holds one that is no number", at);
                writer.WriteNumberValue(fraction);
                return true;
            case byte[]: throw Refused("holds bytes, which a list in a database can't", at);
            default:
                if (Time(value) is not { } time) return false;
                writer.WriteStringValue(time);
                return true;
        }
    }

    // ---- a value

    // SQLite's answer to `value` as the parameter at `at`; null when it isn't one SQLite has a form for.
    private int? Bind(int at, object? value) => value switch
    {
        null => raw.sqlite3_bind_null(Handle, at),
        string text => Text(at, text),
        bool yes => raw.sqlite3_bind_int64(Handle, at, yes ? 1 : 0),
        long number => raw.sqlite3_bind_int64(Handle, at, number),
        int or short or sbyte or byte or ushort or uint => raw.sqlite3_bind_int64(Handle, at, Convert.ToInt64(value, CultureInfo.InvariantCulture)),
        ulong number => raw.sqlite3_bind_int64(Handle, at, Whole(number, at)),
        Int128 number => raw.sqlite3_bind_int64(Handle, at, Whole(number, at)),
        UInt128 number => raw.sqlite3_bind_int64(Handle, at, Whole(number, at)),
        System.Numerics.BigInteger number => raw.sqlite3_bind_int64(Handle, at, Whole(number, at)),
        double number => Fraction(at, number),
        float number => Fraction(at, number),
        Half number => Fraction(at, (double)number),
        decimal number => Fraction(at, (double)number),
        byte[] bytes => bytes.Length == 0 ? raw.sqlite3_bind_zeroblob(Handle, at, 0) : raw.sqlite3_bind_blob(Handle, at, bytes),
        _ => Time(value) is { } time ? Text(at, time) : null,
    };

    // A moment, a day or a time of day, as a column holds one; null when `value` is none of them.
    private string? Time(object value) => value switch
    {
        DateTimeOffset moment => moment.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture),
        DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        TimeOnly time => time.ToString("HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture),
        _ => null,
    };

    private int Text(int at, string text)
    {
        // no bytes at all is what SQLite takes for empty, so a text of none goes as one
        if (text.Length == 0) return raw.sqlite3_bind_text(Handle, at, text);
        const int Short = 512;
        var encoding = System.Text.Encoding.UTF8;
        Span<byte> bytes = encoding.GetMaxByteCount(text.Length) <= Short ? stackalloc byte[Short] : new byte[encoding.GetByteCount(text)];
        return raw.sqlite3_bind_text(Handle, at, (ReadOnlySpan<byte>)bytes[..encoding.GetBytes(text, bytes)]);
    }

    private long Whole(System.Numerics.BigInteger number, int at)
        => number >= long.MinValue && number <= long.MaxValue ? (long)number
            : throw Refused("is a whole number bigger than a database holds (64 bits)", at);

    private int Fraction(int at, double number)
        => !double.IsNaN(number) ? raw.sqlite3_bind_double(Handle, at, number)
            : throw Refused("is no number", at);

    private global::app.error.AppException Refused(string why, int at)
        => new(new Error($"The value of @{_name[at - 1]} {why}.", "ValueRefused", 400));
}
