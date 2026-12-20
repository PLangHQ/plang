using System.Collections.Immutable;

namespace app.type.item.list;

public partial class @this
{
    /// <summary>A change to a list's rows: the <paramref name="Out"/> rows from row <paramref name="At"/> taken out and
    /// <paramref name="In"/> put in their place. Every change a list makes is one (an append takes none out; a remove puts
    /// none in; a chunk laid out takes its one row out and puts its elements in).</summary>
    private protected sealed record Edit(int At, int Out, ImmutableList<object?> In)
    {
        /// <summary><paramref name="row"/> put in at row <paramref name="at"/>.</summary>
        public Edit(int at, object? row) : this(at, 0, ImmutableList.Create(row)) { }
    }

    /// <summary>A list's rows with what is known of them from their birth. A row is one element, or a chunk over a
    /// program's structure, which grows where it stands and so is asked its count at a read; another list's rows joining
    /// a value are laid out as its own at the join, since a value never grows. The rows never change: an edit answers
    /// new rows, swapped in whole (one swap, so a reader never sees rows with another's facts).</summary>
    private protected sealed class Held
    {
        /// <summary>The rows, in order.</summary>
        public ImmutableList<object?> Items { get; }

        // the chunk rows, each over a structure: its row and its list, in row order
        private readonly ImmutableList<(int Row, @this List)> _live;

        private Held(ImmutableList<object?> items, ImmutableList<(int Row, @this List)> live)
        {
            Items = items;
            _live = live;
        }

        /// <summary>Rows holding no chunk, each one element. O(1).</summary>
        public Held(ImmutableList<object?> items) : this(items, ImmutableList<(int, @this)>.Empty) { }

        /// <summary><paramref name="items"/> as <paramref name="like"/>'s rows are, row for row (their copies, their
        /// clones): every chunk in its place. O(1).</summary>
        public Held(ImmutableList<object?> items, Held like) : this(items, like._live) { }

        /// <summary>How many rows are chunks. O(1).</summary>
        public int Chunks => _live.Count;

        /// <summary>The lists the chunk rows are over, in row order. O(live chunks).</summary>
        public IEnumerable<@this> Lists => _live.Select(chunk => chunk.List);

        /// <summary>The element count: every row one element, each chunk its list's count, asked now (a structure
        /// grows). O(live chunks), bounded by layer depth; O(1) with none.</summary>
        public int Count
        {
            get
            {
                var count = Items.Count - _live.Count;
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
            return row < Items.Count;
        }

        /// <summary>The edit putting <paramref name="rows"/> in at the element <paramref name="index"/> (clamped to
        /// [0, Count]): inside a chunk, among its elements laid out in its place. O(live chunks); inside a chunk, O(its
        /// count).</summary>
        public Edit Inserted(int index, ImmutableList<object?> rows)
        {
            if (!Locate(System.Math.Max(index, 0), out int at, out int offset, out @this? inner)) return new(Items.Count, 0, rows);
            return inner == null ? new(at, 0, rows) : new(at, 1, inner.Laid.InsertRange(offset, rows));
        }

        /// <summary>The rows <paramref name="edit"/> makes of these: the chunks it took out gone, those after it moved, a
        /// chunk it put in held where it stands. O(log n) plus what it puts in, plus the chunks moved, O(live chunks).</summary>
        public Held Apply(Edit edit)
        {
            var items = (edit.Out == 0 ? Items : Items.RemoveRange(edit.At, edit.Out)).InsertRange(edit.At, edit.In);
            var end = edit.At + edit.Out;
            var by = edit.In.Count - edit.Out;
            var live = _live.IsEmpty ? _live : _live.RemoveAll(chunk => chunk.Row >= edit.At && chunk.Row < end);
            if (by != 0 && !live.IsEmpty) live = live.ConvertAll(chunk => chunk.Row >= end ? (chunk.Row + by, chunk.List) : chunk);
            var joined = false;
            for (var i = 0; i < edit.In.Count; i++)
            {
                if (edit.In[i] is not Chunk { List: var list }) continue;
                live = live.Add((edit.At + i, list));
                joined = true;
            }
            return new(items, joined ? live.Sort((a, b) => a.Row.CompareTo(b.Row)) : live);
        }
    }
}
