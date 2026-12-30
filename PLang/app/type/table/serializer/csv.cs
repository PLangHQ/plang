using System.Collections.Immutable;

namespace app.type.table.serializer;

/// <summary>
/// Reader for the <c>table</c> shape encoded as <c>csv</c>. Turns the type's own
/// raw form (a csv string) into a <see cref="app.type.table.@this"/> grid, for the table's token reader
/// (<see cref="Reader"/>, keyed at <c>(table, csv)</c>).
///
/// <para>The first record is the header row; each following record becomes a row
/// keyed by header. RFC-4180 quoting is honoured — a quoted field may contain
/// commas, newlines, and doubled quotes (<c>""</c> → <c>"</c>).</para>
/// </summary>
public static class csv
{
    public static object? Read(object raw, string? kind, global::app.actor.context.@this context)
    {
        // Content off I/O rides as binary bytes; the csv is text — decode through
        // the text type (it owns bytes→string), then parse.
        if (raw is not (string or byte[])) return raw;
        string text = new global::app.type.item.text.@this(raw, context.App.type.list[typeof(global::app.type.item.text.@this)]).ToString();

        var column = new global::app.type.property.list.@this();
        var rows = ImmutableList.CreateBuilder<object?>();
        List<string> headers = [];
        row.@this? row = null;
        var record = new record(text);
        while (record.Next())
        {
            for (int c = 0; record.Field() is { } cell; c++)
            {
                if (row == null) headers.Add(cell);
                // a cell past the last header is nowhere to be read by
                else if (c < headers.Count) row[c] = cell;
            }
            if (row != null)
            {
                rows.Add(row.Make());
                row.Clear();
                continue;
            }
            // a csv says nothing of what is in a column, so every one is text
            foreach (var header in headers)
                column.Add(new global::app.type.property.@this { Name = header, Type = context.App.type.list["text"] });
            row = new row.@this(headers, context.App.type.list["dict"]);
        }
        // csv is how the characters were read; what they are is a table
        return new global::app.type.table.@this(column, rows.ToImmutable(), context.App.type.list["table"]);
    }

    // The records of a csv, and the fields of each, one after another as they are asked for. RFC-4180: a field is quoted
    // when it opens with '"'; inside a quoted field a doubled '"' is a literal quote and commas/newlines are data.
    // Unquoted fields end at the next comma or line break.
    private ref struct record(string text)
    {
        private readonly System.Text.StringBuilder _field = new();
        private int _at;
        private bool _isOpen;

        /// <summary>To the next record; false when there is none (half a line break is none).</summary>
        public bool Next() => _isOpen = !text.AsSpan(_at).TrimStart('\r').IsEmpty;

        /// <summary>The record's next field; null when it has no more.</summary>
        public string? Field()
        {
            if (!_isOpen) return null;

            // a field with no quote in it, and no line break to leave out, is as it stands in the text
            var rest = text.AsSpan(_at);
            var end = rest.IndexOfAny(",\"\r\n");
            if (end >= 0 && rest[end] is ',' or '\n') return Ended(rest[..end].ToString(), _at + end);

            _field.Clear();
            bool isQuoted = false;
            for (int i = _at; i < text.Length; i++)
            {
                char ch = text[i];
                if (isQuoted)
                {
                    if (ch != '"') _field.Append(ch);
                    else if (i + 1 < text.Length && text[i + 1] == '"') { _field.Append('"'); i++; }
                    else isQuoted = false;
                    continue;
                }
                switch (ch)
                {
                    case '"' when _field.Length == 0:
                        isQuoted = true;
                        break;
                    case ',' or '\n':
                        return Ended(_field.ToString(), i);
                    case '\r':
                        break; // swallow; the '\n' closes the record
                    default:
                        _field.Append(ch);
                        break;
                }
            }
            // the last field, with no line break after it
            _at = text.Length;
            _isOpen = false;
            return _field.ToString();
        }

        // `field`, which the comma or the line break at `end` closes: a line break closes its record too
        private string Ended(string field, int end)
        {
            _isOpen = text[end] == ',';
            _at = end + 1;
            return field;
        }
    }
}
