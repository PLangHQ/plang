namespace app.module.db.@event;

using Action = global::app.goal.step.action.@this;
using Column = global::app.module.db.table.column.@this;
using Rows = global::app.type.table.@this;
using Source = global::app.module.db.source.@this;
using Table = global::app.module.db.table.@this;
using Touch = global::app.module.db.touch.table.@this;
using When = global::app.@event.When;

/// <summary>
/// The events on tables that one step starts. The database the step is on says what the statement touches before it runs it
/// (<see cref="Before"/>), and hands over the rows that were saved (<see cref="Add"/>); each event's goal then runs once,
/// however many rows and statements there were. It is made only for a step some event may be for.
/// </summary>
public sealed class @this
{
    private readonly Action _action;
    private readonly actor.context.@this _context;
    private readonly Source _source;
    private readonly global::app.@event.list.@this _event;
    // what the step touches of the tables an event is on, as the database said it last
    private IReadOnlyList<Touch> _touch = [];
    // what ran before the statement: a statement that is run again doesn't start it again
    private readonly HashSet<(global::app.type.item.@this Item, string Moment)> _before = [];
    // the rows that were saved, those of one table and one moment together
    private readonly List<(string Table, string Moment, Rows Rows)> _rows = [];
    // whether an event stopped the step, so that its statement never ran
    private bool _isStopped;

    /// <summary>Those <paramref name="action"/>, on <paramref name="source"/>, starts.</summary>
    internal @this(ISql action, Source source)
    {
        _action = action.Action;
        _context = action.Context;
        _source = source;
        _event = _context.Actor!.@event;
    }

    // ---- what a database asks

    /// <summary>Whether an event is on the table <paramref name="name"/>, or on a column of it.</summary>
    public bool Has(string name)
    {
        var table = Table(name);
        return IsOn(table) || IsOn(table.column);
    }

    /// <summary>Whether the rows of the table <paramref name="name"/> are to be handed over once the
    /// <paramref name="moment"/> (insert, update, delete) is saved.</summary>
    public bool IsAfter(string name, string moment)
    {
        var table = Table(name);
        return IsOn(table, moment, When.after) || moment == "update" && IsOn(table.column, moment, When.after);
    }

    /// <summary>Whether an event is before the <paramref name="moment"/> (insert, update, delete) of the table
    /// <paramref name="name"/>, or of a column of it.</summary>
    public bool IsBefore(string name, string moment)
    {
        var table = Table(name);
        return IsOn(table, moment, When.before) || moment == "update" && IsOn(table.column, moment, When.before);
    }

    /// <summary>Whether what is before the <paramref name="moment"/> of the table <paramref name="name"/> has run for this step.
    /// Where it hasn't, the statement wasn't known to do that, and may not.</summary>
    public bool IsRun(string name, string moment) => _before.Contains((Table(name), moment));

    /// <summary>Runs what is before the things <paramref name="touch"/> says the statement does, each event once for the step. The
    /// database holds nothing for the step meanwhile, since the goals may write to it themselves. An event that fails or answers
    /// for the step is the answer, and the statement isn't run; null when it is to be.</summary>
    public async Task<data.@this?> Before(IReadOnlyList<Touch> touch)
    {
        _touch = touch;
        foreach (var each in touch)
            foreach (var (item, moment) in Moment(each))
            {
                if (!_before.Add((item, moment)) || !IsOn(item, moment, When.before)) continue;
                var on = await _event.On(item, _context.CancellationToken);
                var about = new data.@this("", new global::app.goal.step.action.option(_action, _context), context: _context);
                if (await on[moment]!.before.Start(item, _context, about) is not { } answer || answer is { Success: true, Handled: false }) continue;
                _isStopped = true;
                // it answers for this step, and the steps after go on
                answer.Handled = false;
                return answer;
            }
        return null;
    }

    /// <summary>Takes in <paramref name="rows"/>, which the <paramref name="moment"/> (insert, update, delete) saved in the table
    /// <paramref name="name"/>: as they are, and as they were when the database can say it.</summary>
    public void Add(string name, string moment, Rows rows) => _rows.Add((name, moment, rows));

    // ---- when it is done

    /// <summary>Runs what is after: for the rows that were saved, also when the step then failed, and for a step that worked out
    /// what it read, handed <paramref name="answer"/>, the step's own. The answer is that one, unless an event failed: what was
    /// saved stays.</summary>
    internal async Task<data.@this> After(data.@this answer)
    {
        if (_isStopped) return answer;
        data.@this? failed = null;
        foreach (var (name, moment, rows) in _rows) await Start(Table(name), moment, rows);
        foreach (var (name, moment, rows) in _rows.Where(each => each.Moment == "update"))
            foreach (var column in Bound(Table(name), rows.Column.Select(column => column.Name), moment))
                if (Changed(rows, column) is { } changed) await Start(column, moment, changed);

        if (!answer.Success) return answer;
        foreach (var touch in _touch.Where(touch => touch.IsSelected)) await Hand(Table(touch.Table.Name), "select", answer);
        foreach (var touch in _touch.Where(touch => touch.IsSelected))
            foreach (var column in Bound(Table(touch.Table.Name), touch.Read!, "select")) await Hand(column, "select", answer);
        return failed ?? answer;

        Task Start(global::app.type.item.@this item, string moment, Rows rows) => Hand(item, moment, new data.@this("", rows, context: _context));

        async Task Hand(global::app.type.item.@this item, string moment, data.@this data)
        {
            if (!IsOn(item, moment, When.after)) return;
            var on = await _event.On(item, _context.CancellationToken);
            var done = await on[moment]!.after.Start(item, data, _context);
            if (!done.Success) failed ??= done;
        }
    }

    // The rows of `rows` that `column` was changed in; null when it was in none. With nothing old nobody knows, and then a
    // statement that writes the column counts.
    private Rows? Changed(Rows rows, Column column)
        => rows.HasOld ? rows.Changed(column.Name)
            : _touch.Any(touch => string.Equals(touch.Table.Name, column.Table.Name, StringComparison.OrdinalIgnoreCase) && touch.Update?.Contains(column.Name, StringComparer.OrdinalIgnoreCase) == true) ? rows : null;

    // ---- which events are for what

    // The table `name`, as the events know it.
    private Table Table(string name) => _source.Root.table[name];

    // What `touch` says is done, each thing by the item an event on it is bound to and its moment.
    private IEnumerable<(global::app.type.item.@this Item, string Moment)> Moment(Touch touch)
    {
        var table = Table(touch.Table.Name);
        if (touch.Insert != null) yield return (table, "insert");
        if (touch.Update != null) yield return (table, "update");
        if (touch.Delete != null) yield return (table, "delete");
        if (touch.IsSelected) yield return (table, "select");
        foreach (var column in Bound(table, touch.Update ?? [], "update")) yield return (column, "update");
        if (!touch.IsSelected) yield break;
        foreach (var column in Bound(table, touch.Read!, "select")) yield return (column, "select");
    }

    // Those of the columns `name` of `table` that an event of `moment` is on, before it or after it.
    private IEnumerable<Column> Bound(Table table, IEnumerable<string> name, string moment)
        => IsOn(table.column, moment) ? name.Select(each => table.column[each]).Where(column => IsOn(column, moment)) : [];

    // Whether an event is on `item`: for its `moment`, or any when none is said, and on the side `when`, or either. The actor's
    // list of the item is made only when one is.
    private bool IsOn(global::app.type.item.@this item, string? moment = null, When? when = null)
        => _event.Items().Any(each => (moment == null || string.Equals(each.Name, moment, StringComparison.OrdinalIgnoreCase))
            && (when == null || each.When.Value == when) && each.Item.Has(item));
}
