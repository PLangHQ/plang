using System.Collections.Immutable;

namespace app.type.item.list;

public partial class @this
{
    /// <summary>A list's rows by the key its list names for a row (goal.list: a goal by its .pr), each with the row it
    /// stands at. A key names one row: the index refuses a second row under a key it holds, at its making and at every
    /// edit it follows, laid-out rows too. It is of one set of rows; an edit answers the index of the rows it makes.</summary>
    private protected sealed class Keys
    {
        // the list whose Key names a row
        private readonly @this _list;

        // each key's row
        private readonly ImmutableDictionary<object, int> _at;

        /// <summary>The rows this index is of.</summary>
        public ImmutableList<object?> Of { get; }

        private Keys(@this list, ImmutableList<object?> of, ImmutableDictionary<object, int> at)
        {
            _list = list;
            Of = of;
            _at = at;
        }

        /// <summary>The index of <paramref name="rows"/>, by <paramref name="list"/>'s keys. O(n), once per set of rows
        /// nothing follows.</summary>
        public Keys(@this list, ImmutableList<object?> rows) : this(list, rows, ImmutableDictionary<object, int>.Empty)
        {
            var at = _at.ToBuilder();
            for (var i = 0; i < rows.Count; i++) Hold(at, rows[i], i);
            _at = at.ToImmutable();
        }

        /// <summary>The row <paramref name="key"/> names; null when no row has it. O(log n).</summary>
        public int? At(object key) => _at.TryGetValue(key, out var at) ? at : null;

        /// <summary>The index of <paramref name="rows"/>, which <paramref name="edit"/> made of <see cref="Of"/>: the keys of
        /// the rows it took out gone, the rows after it renumbered when it changed how many there are, the keys of the
        /// rows it put in held. O(log n) for each row it takes out and puts in; renumbering, O(n), only for an edit that
        /// changes the count before the last row (an insert, a remove).</summary>
        public Keys Follow(Edit edit, ImmutableList<object?> rows)
        {
            var at = _at.ToBuilder();
            var end = edit.At + edit.Out;
            for (var i = edit.At; i < end; i++)
                if (_list.Key(Of[i]) is { } key) at.Remove(key);
            var by = edit.Count - edit.Out;
            if (by != 0 && end < Of.Count)
                foreach (var (key, row) in _at)
                    if (row >= end) at[key] = row + by;
            for (var i = 0; i < edit.Count; i++) Hold(at, edit[i], edit.At + i);
            return new(_list, rows, at.ToImmutable());
        }

        // `row`, at `place`, held under its key. A key another row holds is the step's mistake (a list.add or list.set
        // of a second row under it), answered as KeyHeld, naming the key and its row; an edit has no answer of its own to
        // carry it, so it travels as the AppException the action answers whole.
        private void Hold(ImmutableDictionary<object, int>.Builder at, object? row, int place)
        {
            if (_list.Key(row) is not { } key) return;
            if (at.TryGetValue(key, out var holder))
                throw new global::app.error.AppException(new global::app.error.@this(
                    $"a list holds one row under a key: '{key}' is held by row {holder}", "KeyHeld", 400));
            at[key] = place;
        }
    }
}
