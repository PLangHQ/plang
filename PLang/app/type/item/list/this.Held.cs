using System.Collections.Immutable;

namespace app.type.item.list;

public partial class @this
{
    /// <summary>A change to a list's rows: the <see cref="Out"/> rows from row <see cref="At"/> taken out and the rows it
    /// puts in set in their place. Every change a list makes is one (an append takes none out; a remove puts none in; a
    /// chunk laid out takes its one row out and puts its elements in). One row put in is held as itself, so an add makes
    /// nothing but the rows' own path.</summary>
    private protected readonly struct Edit
    {
        /// <summary>The first row it takes out, or where it puts its rows in.</summary>
        public int At { get; }

        /// <summary>How many rows it takes out.</summary>
        public int Out { get; }

        // the one row it puts in, when it puts one in; else _rows
        private readonly object? _row;
        private readonly ImmutableList<object?>? _rows;

        /// <summary>At row <paramref name="at"/>, the <paramref name="out"/> rows there taken out, nothing put in.</summary>
        public Edit(int at, int @out) : this(at, @out, ImmutableList<object?>.Empty) { }

        /// <summary>At row <paramref name="at"/>, the <paramref name="out"/> rows there taken out and the one
        /// <paramref name="row"/> put in their place — null a row like any other — held as itself, so a one-row edit
        /// makes no list.</summary>
        public Edit(int at, int @out, object? row)
        {
            At = at;
            Out = @out;
            _row = row;
            _rows = null;
        }

        /// <summary>At row <paramref name="at"/>, the <paramref name="out"/> rows there taken out and
        /// <paramref name="rows"/> put in their place.</summary>
        public Edit(int at, int @out, ImmutableList<object?> rows)
        {
            At = at;
            Out = @out;
            _row = null;
            _rows = rows;
        }

        /// <summary>How many rows it puts in.</summary>
        public int Count => _rows?.Count ?? 1;

        /// <summary>The <paramref name="i"/>th row it puts in.</summary>
        public object? this[int i] => _rows is null ? _row : _rows[i];

        /// <summary><paramref name="items"/> with this edit made. O(log n) plus the rows put in.</summary>
        public ImmutableList<object?> Of(ImmutableList<object?> items) => (_rows, Out) switch
        {
            (null, 0) => At == items.Count ? items.Add(_row) : items.Insert(At, _row),
            (null, 1) => items.SetItem(At, _row),
            (null, _) => items.RemoveRange(At, Out).Insert(At, _row),
            ({ } rows, 0) => items.InsertRange(At, rows),
            ({ } rows, _) when rows.IsEmpty => Out == 1 ? items.RemoveAt(At) : items.RemoveRange(At, Out),
            ({ } rows, _) => items.RemoveRange(At, Out).InsertRange(At, rows),
        };
    }

    /// <summary>One walk over a list's rows: over the ones that are there as they lie, over ones that are read as they are
    /// asked for by their position.</summary>
    private protected struct Walk : IDisposable
    {
        private readonly Open? _open;
        private ImmutableList<object?>.Enumerator _items;
        private int _row = -1;

        public Walk(ImmutableList<object?>.Enumerator items) => _items = items;

        public Walk(Open open) => _open = open;

        public readonly object? Current => _open == null ? _items.Current : _open[_row];

        public bool MoveNext() => _open == null ? _items.MoveNext() : _open.Has(++_row);

        public void Dispose()
        {
            if (_open == null) _items.Dispose();
        }
    }

    /// <summary>A list's rows with what is known of them from their birth. A row is one element, or a chunk over a
    /// program's structure, which grows where it stands and so is asked its count at a read; another list's rows joining
    /// a value are laid out as its own at the join, since a value never grows. The rows never change: an edit answers
    /// new rows, swapped in whole (one swap, so a reader never sees rows with another's facts). Every read of a list's
    /// rows is asked here, so rows that aren't all there yet (<see cref="Open"/>) are read as far as each asks.</summary>
    private protected class Held
    {
        private readonly ImmutableList<object?> _items;

        // the chunk rows, each over a structure: its row and its list, in row order
        private readonly ImmutableList<(int Row, @this List)> _live;

        private Held(ImmutableList<object?> items, ImmutableList<(int Row, @this List)> live)
        {
            _items = items;
            _live = live;
        }

        /// <summary>All the rows, in order.</summary>
        public virtual ImmutableList<object?> Items => _items;

        /// <summary>The row at <paramref name="row"/>. O(log n).</summary>
        public virtual object? this[int row] => _items[row];

        /// <summary>Whether there is a row at <paramref name="row"/>. O(1).</summary>
        public virtual bool Has(int row) => row < _items.Count;

        /// <summary>Whether there is no element: never the count of rows that would have to be read for it.</summary>
        public virtual bool IsEmpty => Count == 0;

        /// <summary>The element count where it is known without a row being read; else -1.</summary>
        public virtual int Known => Count;

        /// <summary>The rows, one after another. O(n) once.</summary>
        public virtual Walk GetEnumerator() => new(_items.GetEnumerator());

        /// <summary>Rows holding no chunk, each one element. O(1).</summary>
        public Held(ImmutableList<object?> items) : this(items, ImmutableList<(int, @this)>.Empty) { }

        /// <summary><paramref name="items"/> as <paramref name="like"/>'s rows are, row for row (their copies, their
        /// clones): every chunk in its place. O(1).</summary>
        public Held(ImmutableList<object?> items, Held like) : this(items, like._live) { }

        /// <summary>The rows with each chunk's elements laid out in its place, one row each. O(1) with no chunk.</summary>
        public ImmutableList<object?> Flat => _live.IsEmpty ? Items
            : ImmutableList.CreateRange(Items.SelectMany(row => row is Chunk chunk ? chunk.List.Slots() : [row]));

        /// <summary>The lists the chunk rows are over, in row order. O(live chunks).</summary>
        public IEnumerable<@this> Lists => _live.Select(chunk => chunk.List);

        /// <summary>The element count: every row one element, each chunk its list's count, asked now (a structure
        /// grows). O(live chunks), bounded by layer depth; O(1) with none.</summary>
        public virtual int Count
        {
            get
            {
                var count = _items.Count - _live.Count;
                foreach (var (_, list) in _live) count += list.CountRaw;
                return count;
            }
        }

        /// <summary>The row an element stands at, and where in the row: a one-element row's offset is 0 and it has no
        /// list; a chunk's offset indexes its list. False when out of range. Each chunk's count is asked once, in row
        /// order, and the rows between chunks are one element each: O(live chunks), never a walk of the rows; O(1) with
        /// none.</summary>
        public bool Locate(int element, out int row, out int offset, out @this? inner)
        {
            row = 0; offset = 0; inner = null;
            if (element < 0) return false;
            int before = 0, next = 0;
            foreach (var (at, list) in _live)
            {
                // the one-element rows from `next` up to the chunk
                if (element < before + at - next) { row = next + element - before; return true; }
                before += at - next;
                var width = list.CountRaw;
                if (element < before + width) { row = at; offset = element - before; inner = list; return true; }
                before += width;
                next = at + 1;
            }
            row = next + element - before;
            return Has(row);
        }

        /// <summary>The edit putting <paramref name="rows"/> in at the element <paramref name="index"/> (clamped to
        /// [0, Count]): inside a chunk, among its elements laid out in its place. O(live chunks); inside a chunk, O(its
        /// count).</summary>
        public Edit Inserted(int index, ImmutableList<object?> rows)
        {
            if (!Locate(System.Math.Max(index, 0), out int at, out int offset, out @this? inner)) return new(Items.Count, 0, rows: rows);
            return inner == null ? new(at, 0, rows: rows) : new(at, 1, rows: inner.Laid.InsertRange(offset, rows));
        }

        /// <summary>The edit putting one <paramref name="row"/> in at the element <paramref name="index"/>, as
        /// <see cref="Inserted(int, ImmutableList{object?})"/> does rows, held as itself.</summary>
        public Edit Inserted(int index, object? row)
        {
            if (!Locate(System.Math.Max(index, 0), out int at, out int offset, out @this? inner)) return new(Items.Count, 0, row);
            return inner == null ? new(at, 0, row) : new(at, 1, rows: inner.Laid.Insert(offset, row));
        }

        /// <summary>The rows <paramref name="edit"/> makes of these: the chunks it took out gone, those after it moved, a
        /// chunk it put in held where it stands. O(log n) plus what it puts in, plus the chunks moved, O(live chunks).</summary>
        public Held Apply(Edit edit)
        {
            var items = edit.Of(Items);
            var live = _live.IsEmpty ? _live : Left(edit.At, edit.Out, edit.Count - edit.Out);
            var joined = false;
            for (var i = 0; i < edit.Count; i++)
            {
                if (edit[i] is not Chunk { List: var list }) continue;
                live = live.Add((edit.At + i, list));
                joined = true;
            }
            return new(items, joined ? live.Sort((a, b) => a.Row.CompareTo(b.Row)) : live);
        }

        // The chunks an edit leaves: those in the `out` rows from row `at` gone, those after them moved `by` rows. Asked
        // only of rows holding chunks, so an edit to rows holding none makes nothing for them. O(live chunks).
        private ImmutableList<(int Row, @this List)> Left(int at, int @out, int by)
        {
            var end = at + @out;
            var live = _live.RemoveAll(chunk => chunk.Row >= at && chunk.Row < end);
            return by == 0 || live.IsEmpty ? live : live.ConvertAll(chunk => chunk.Row >= end ? (chunk.Row + by, chunk.List) : chunk);
        }
    }
}
