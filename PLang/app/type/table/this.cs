namespace app.type.table;

/// <summary>
/// PLang <c>table</c> value — a grid of rows and columns with named headers.
/// <c>table</c> names tabular data <em>by shape</em> (rows navigated by index,
/// cells by column name); <c>csv</c> and <c>xlsx</c> are encodings of that shape
/// (the reader dispatches on <c>(table, csv)</c> / <c>(table, xlsx)</c>): they say how to
/// read characters nobody has opened, and a table that was read has no kind, as an
/// opened json is a <c>dict</c>. This is the sibling of <c>dict</c>
/// (a tree navigated by key) — grouping csv and xlsx under one type is what lets
/// a renderer draw a grid by dispatching on <c>type=table</c> alone.
///
/// <para>The grid is held column-named: each row is a dictionary keyed by the
/// header, so navigation reads naturally — <c>%t.rows%</c> is the row list,
/// <c>%t.rows[0]["amount"]%</c> a cell, <c>%t.count%</c> the height. The
/// header order is preserved on <see cref="Headers"/> so a re-render keeps column
/// order. <c>foreach %t%</c> iterates the rows directly.</para>
/// </summary>
// TODO (not built yet): per-column formatting. Let a goal declare a column's
// plang type/format —
//     - format of %t["amount"] is currency with 0 decimal points, %t["created"] as datetime
// — and apply it as the grid enumerates, so each cell materialises as the right
// plang type (number/currency, datetime) instead of the raw string. When added,
// EnumerateItems/Navigate would type each cell through the per-column format
// rather than letting it lift to its default (text/number) type.
[global::app.Attributes.PlangType("table")]
[global::app.Attributes.Format("csv", "text/csv")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.IEncode<@this>
{
    /// <summary>Table's format (csv) is text: written as text writes.</summary>
    public static System.Threading.Tasks.Task<global::app.data.@this> Encode(System.IO.Stream stream,
        global::app.data.@this data, global::app.actor.context.@this context, global::app.View view,
        System.Text.Encoding? encoding, System.Threading.CancellationToken ct)
        => global::app.type.item.text.@this.Encode(stream, data, context, view, encoding, ct);

    /// <summary>Column headers in source order.</summary>
    public IReadOnlyList<string> Headers { get; }

    /// <summary>Rows, each keyed by header — the navigation surface (<c>%t.rows[0]["amount"]%</c>).</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows { get; }

    /// <summary>Its type's kind; null for a table that was read, whatever format it was read from.</summary>
    public string? Kind => Type.kind.IsEmpty ? null : Type.kind.Name;

    /// <summary>A grid, born holding <paramref name="type"/>, the app's <c>table</c>.</summary>
    public @this(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyDictionary<string, object?>> rows, global::app.type.@this type)
        : base(type)
    {
        Headers = headers;
        Rows = rows;
    }

    /// <summary>
    /// Navigate <c>rows</c> (the row list), <c>headers</c> (the column names) and <c>count</c> (the
    /// row count, as list and dict answer it). Indexing and cell access fall out of normal list/dict
    /// navigation (<c>%t.rows[0]["amount"]%</c>, <c>%t.headers.count%</c>).
    /// </summary>
    public override System.Threading.Tasks.ValueTask<global::app.data.@this> Get(
        global::app.data.@this parent, string key)
        => System.Threading.Tasks.ValueTask.FromResult(key.ToLowerInvariant() switch
        {
            "rows" => new global::app.data.@this("rows", Rows, parent: parent),
            "headers" => new global::app.data.@this("headers", Headers, parent: parent),
            "count" => new global::app.data.@this(key, Rows.Count, parent: parent),
            _ => parent.Context.NotFound(key),
        });

    /// <summary>Writes itself as an array of rows, each row an object keyed by header that writes itself
    /// (<see cref="EnumerateItems"/> hands each out as its own Data); the writer decides how a list of
    /// objects looks — json on a json channel, json text on a text one.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.BeginArray(Rows.Count);
        foreach (var (_, row) in EnumerateItems(writer.Context))
            await row.Output(writer);
        writer.EndArray();
    }

    /// <summary>In plang's own format it writes its headers beside its rows, each row as the dict it is: rows alone can't
    /// say the headers of a table that has none.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.item.wire.kind.plang.Writer writer)
    {
        writer.BeginObject();
        writer.Name("headers");
        writer.BeginArray(Headers.Count);
        foreach (var header in Headers) writer.String(header);
        writer.EndArray();
        writer.Name("rows");
        writer.BeginArray(Rows.Count);
        foreach (var (_, row) in EnumerateItems(writer.Context)) await row.Peek().Output(writer);
        writer.EndArray();
        writer.EndObject();
    }

    /// <summary><c>foreach %t%</c> iterates the rows — each row a dict keyed by header.</summary>
    public override System.Collections.Generic.IEnumerable<(global::app.data.@this key, global::app.data.@this value)>
        EnumerateItems(global::app.actor.context.@this? context)
    {
        int i = 0;
        foreach (var row in Rows)
            yield return (new global::app.data.@this("", i++, context: context),
                          new global::app.data.@this("", row, context: context));
    }

    /// <summary>A table with no rows is empty, whatever headers it has.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context) => new(Rows.Count == 0);

    /// <summary>A table holds its rows by position.</summary>
    public override bool IsSequence => true;
}
