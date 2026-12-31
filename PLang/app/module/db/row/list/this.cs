using System.Collections;
using Code = app.type.item.variable.code.@this;
using Item = app.type.item.@this;

namespace app.module.db.row.list;

/// <summary>
/// The rows a step writes: each in the list it gives, the one a form is, or, when it gives neither, the one its values say.
/// A name in the SQL takes its value from a field of the row, asked for as a variable's path is (<c>title</c>,
/// <c>customer.name</c>), or it is the same for every row. The paths are read once, for all the rows.
/// </summary>
internal sealed class @this : IEnumerable<data.@this?>
{
    // each as the step wrote it, and what it reads as
    private readonly Dictionary<string, (string Text, Code Code)> _field = new(StringComparer.OrdinalIgnoreCase);
    private readonly Item? _row;
    private readonly actor.context.@this _context;

    /// <summary>What is the same for every row, by its name in the SQL; null when nothing is.</summary>
    internal dict? Value { get; }

    /// <summary>Whether they are a list's, so that there may be any number of them; a form is one.</summary>
    internal bool IsList => _row?.IsSequence == true;

    /// <summary>The one row that <paramref name="value"/> says.</summary>
    internal @this(dict? value, actor.context.@this context)
    {
        Value = value;
        _context = context;
    }

    /// <summary>The rows of <paramref name="row"/>, a list or a form, whose fields <paramref name="field"/> names, each by the
    /// name it has in the SQL; the other names have their value in <paramref name="value"/>. A name that is in both, or no
    /// name at all in <paramref name="field"/>, is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
    internal @this(Item row, dict? field, dict? value, actor.context.@this context) : this(value, context)
    {
        _row = row;
        if (!IsList && row.Rows(context) == null)
            throw Refused($"Row is a {row.Type.Name}, and it has to be a list of rows, or one row: a dict, or a row of a table.", "RowRefused");
        foreach (var entry in field?.Entries(context) ?? [])
        {
            if (value?.Has(entry.Name) == true)
                throw Refused($"@{entry.Name} is in both Field and Value. It is a field of the row, or the same for every row.", "FieldTwice");
            var text = entry.Peek().RawText ?? "";
            var path = new global::app.type.item.variable.parser.@this(text, context.App.type.list);
            // a path with a ! reaches past the row, into what holds it
            _field[entry.Name] = path.Path() is { IsProgram: true } code ? (text, code)
                : throw Refused($"@{entry.Name} takes its value from the field '{text}', which can't be one"
                    + (path.Error.Count > 0 ? $": {path.Error[0].Message}" : "."), "FieldRefused");
        }
        if (_field.Count == 0)
            throw Refused("The step gives a row and doesn't say which of its fields to write. "
                + "Say each column and its field: insert %form% into users, name=fullName; or, when the names are the same: only name, email.", "FieldMissing");
    }

    /// <summary>Whether <paramref name="name"/> in the SQL takes its value from a row.</summary>
    internal bool Has(string name) => _field.ContainsKey(name);

    /// <summary>Each name that takes its value from a row.</summary>
    internal IEnumerable<string> Name => _field.Keys;

    /// <summary>What <paramref name="row"/> has for <paramref name="name"/>: not there when the row lacks that field and is one
    /// that may. A table's row has all its columns, so there it is thrown, and so it is for a row that has no fields at
    /// all.</summary>
    internal async ValueTask<data.@this> Field(string name, data.@this row, actor.context.@this context)
    {
        var (text, code) = _field[name];
        var field = await code.Start(context, row);
        // asked again by a name, so that the error can say it
        if (!field.Success) throw new global::app.error.AppException((await code.Start(context, row.Copy("row"))).Error ?? field.Error!);
        if (field.IsInitialized || !row.Peek().IsSequence && row.Peek().Rows(context) != null) return field;
        throw Refused($"The row is a {row.Peek().Type.Name}, which has no field '{text}'.", "RowRefused");
    }

    /// <summary>The id <paramref name="row"/> is to have: its own, or the one the step gives beside it; null when there is
    /// none.</summary>
    internal async ValueTask<data.@this?> Id(data.@this? row, actor.context.@this context)
    {
        var id = Has("id") ? await Field("id", row!, context) : Value?.Get("id", context);
        return id is { IsInitialized: true } && await id.Value() is { IsNull: false } ? id : null;
    }

    /// <summary><paramref name="error"/>, which stopped <paramref name="row"/>, the one at <paramref name="place"/> (the first
    /// is 1): it says which row of a list that is, and, when a column that has to have a value got none, which of its fields
    /// the row has nothing in.</summary>
    internal async ValueTask<Error> Stopped(Error error, data.@this? row, int place, actor.context.@this context)
    {
        if (row == null || context.CancellationToken.IsCancellationRequested) return error;
        var empty = new List<string>();
        if (error.Key == "ValueMissing")
            foreach (var (name, (text, _)) in _field)
                if (await Field(name, row, context) is var field && (!field.IsInitialized || await field.Value() is null or { IsNull: true }))
                    empty.Add(text);
        if (!IsList && empty.Count == 0) return error;
        var words = (IsList ? $"Row {place}: " : "") + error.Message
            + (empty.Count > 0 ? $" The row has nothing in: {string.Join(", ", empty)}." : "");
        return new Error(words, error.Key, error.Status) { list = [error] };
    }

    private global::app.error.AppException Refused(string why, string key) => new(new Error(why, key, 400));

    /// <summary>Each row; null for the one that values alone say.</summary>
    public IEnumerator<data.@this?> GetEnumerator()
    {
        IEnumerable<data.@this?> rows = _row == null ? [null] : IsList ? _row.Rows(_context)! : [new data.@this("row", _row, context: _context)];
        return rows.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
