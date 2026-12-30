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

    // whether it reads the values of a list
    private readonly bool _isListed;

    /// <summary><paramref name="handle"/>, prepared from <paramref name="sql"/> under <paramref name="allow"/>; it reads the
    /// values of a list when <paramref name="isListed"/>.</summary>
    internal @this(sqlite3_stmt handle, string sql, allow.@this allow, bool isListed, global::app.type.list.@this type)
    {
        Handle = handle;
        Sql = sql;
        Allow = allow;
        _isListed = isListed;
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

    /// <summary>Whether it is kept when its run is done.</summary>
    internal bool IsKept { get; set; }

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
    internal object?[] Row() => Column.Row(Handle);

    /// <summary>Its run is done: it is as it was before, no value held and no row stood on; closed when it isn't kept.</summary>
    internal void Give()
    {
        raw.sqlite3_reset(Handle);
        raw.sqlite3_clear_bindings(Handle);
        Answer = null;
        if (!IsKept) Close();
    }

    /// <summary>Gone for good.</summary>
    internal void Close() => raw.sqlite3_finalize(Handle);

    /// <summary>Gives each <c>@name</c> its value from <paramref name="value"/>, as a value and never as SQL, and
    /// <c>@id</c> the value of <paramref name="id"/>, a new row's, which the SQL then has to name. One that has no value
    /// stops it.</summary>
    internal async ValueTask Bind(dict? value, global::app.data.@this? id, actor.context.@this context)
    {
        if (id != null && !_name.Any(IsId))
            throw new global::app.error.AppException(new Error(
                "The SQL of an insert names the new row's id: insert into users (id, name) values (@id, @name). "
                + "plang gives @id its value when the step says none.", "SqlIdMissing", 400));
        for (var i = 0; i < _name.Length; i++)
        {
            var name = _name[i];
            var isId = id != null && IsId(name);
            if (!isId && value?.Has(name) != true)
                throw new global::app.error.AppException(new Error($"The SQL has @{name}, and no value is given for it.", "SqlValueMissing", 400));
            // a value held as C# has it is given as it is; any other is asked for it
            var code = isId ? await Bind(i + 1, id!, context)
                : Bind(i + 1, value!.Stored(name)) ?? await Bind(i + 1, value.Get(name, context)!, context);
            if (code == raw.SQLITE_OK) continue;
            throw new global::app.error.AppException(code == raw.SQLITE_TOOBIG
                ? new Error($"The value of @{name} is longer than the database takes.", "SqlTooLong", 413)
                : new connection.fault.@this(code, null).Error);
        }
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
            return Bind(at, item.IsLeaf ? item.Clr<object>() : item) ?? Text(at, await view.Text(judged, context) ?? "");
        }
        catch (global::app.type.item.sensitive.InsideException secret) { throw View.Send.Inside(secret, data.Name); }
    }

    private bool IsId(string name) => string.Equals(name, "id", StringComparison.OrdinalIgnoreCase);

    // ---- a list

    // SQLite's answer to `list`, one value however long it is: its json, each value in it written as its column holds it.
    // SQL that only compares with the json finds nothing and says nothing, so a select has to read the values in it.
    private async ValueTask<int> List(int at, global::app.type.item.@this list, View view, actor.context.@this context)
    {
        if (IsReading && !_isListed)
            throw new global::app.error.AppException(new Error(
                $"@{_name[at - 1]} is a list, and the SQL doesn't read what is in it: where id in (select value from json_each(@{_name[at - 1]})).",
                "SqlListUnread", 400));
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
            else if (Write(writer, at, item.IsLeaf ? item.Clr<object>() : item)) { }
            else if (item.Rows(context) != null) writer.WriteRawValue(await view.Text(row, context) ?? "null", skipInputValidation: true);
            else writer.WriteStringValue(await view.Text(row, context));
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
