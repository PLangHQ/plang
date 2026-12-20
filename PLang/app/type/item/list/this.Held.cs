using System.Collections.Immutable;

namespace app.type.item.list;

public partial class @this
{
    /// <summary>A list's rows with what is known of them from their birth. A row is one element, or a chunk over a
    /// program's structure, which grows where it stands and so is asked its count at a read; another list's rows joining
    /// a value are laid out as its own at the join, since a value never grows. The rows never change: an edit answers
    /// new rows, swapped in whole (one swap, so a reader never sees rows with another's facts), carrying the row it put
    /// in and the row it took out, so whatever is kept by the rows (their index by key) follows them.</summary>
    private protected sealed class Held
    {
        /// <summary>The rows, in order.</summary>
        public ImmutableList<object?> Items { get; }

        // the chunk rows, each over a structure: its row and its list, in row order
        private readonly ImmutableList<(int Row, @this List)> _live;

        /// <summary>The one-element row this edit put in, when it put one in.</summary>
        public object? Added { get; }

        /// <summary>The one-element row this edit took out, when it took one out.</summary>
        public object? Removed { get; }

        /// <summary>Whether this edit laid rows out in a way an index kept by the rows can't follow row by row (a chunk
        /// laid out as its elements): what is kept by the rows is made again from them.</summary>
        public bool Laid { get; }

        private Held(ImmutableList<object?> items, ImmutableList<(int Row, @this List)> live,
            object? added = null, object? removed = null, bool laid = false)
        {
            Items = items;
            _live = live;
            Added = added;
            Removed = removed;
            Laid = laid;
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

        /// <summary>The rows with <paramref name="row"/> at the end. O(log n); a value's rows laid out, O(its rows).</summary>
        public Held Add(object? row) => Insert(Items.Count, row);

        /// <summary>The rows with <paramref name="row"/> at row <paramref name="at"/>. A list joining answers how it joins
        /// (<see cref="Join"/>); any other row is one element. O(log n) plus the chunks after it moved, O(live chunks).</summary>
        public Held Insert(int at, object? row)
            => row is Chunk { List: var list } ? list.Join(this, at) : new(Items.Insert(at, row), Moved(at, 1), added: row);

        /// <summary>The rows with one chunk over <paramref name="list"/>, a structure, at row <paramref name="at"/>: read in
        /// place as it grows. O(log n) plus the chunks after it moved, O(live chunks).</summary>
        public Held Hold(int at, @this list)
            => new(Items.Insert(at, new Chunk(list)), Moved(at, 1).Add((at, list)).Sort((a, b) => a.Row.CompareTo(b.Row)));

        /// <summary>The rows with <paramref name="rows"/>, a value's, laid out at row <paramref name="at"/>, their chunks
        /// with them. O(its rows) plus the chunks moved.</summary>
        public Held Lay(int at, Held rows)
        {
            var live = Moved(at, rows.Items.Count).AddRange(rows._live.Select(chunk => (chunk.Row + at, chunk.List)));
            return new(Items.InsertRange(at, rows.Items), live.Sort((a, b) => a.Row.CompareTo(b.Row)), laid: true);
        }

        /// <summary>The rows without the one-element row at <paramref name="at"/> (a chunk is laid out before an edit
        /// reaches inside it). O(log n) plus the chunks after it moved, O(live chunks).</summary>
        public Held RemoveAt(int at) => new(Items.RemoveAt(at), Moved(at + 1, -1), removed: Items[at]);

        /// <summary>The rows with the one-element row at <paramref name="at"/> become <paramref name="row"/>. O(log n).</summary>
        public Held SetItem(int at, object? row) => new(Items.SetItem(at, row), _live, added: row, removed: Items[at]);

        /// <summary>The rows with the chunk at <paramref name="at"/> over <paramref name="inner"/> laid out as its
        /// elements, a row each: what it holds now is the rows' own. O(its count).</summary>
        public Held Unfold(int at, @this inner)
        {
            var slots = inner.Slots().ToArray();
            var live = _live.RemoveAll(chunk => chunk.Row == at);
            live = live.ConvertAll(chunk => chunk.Row > at ? (chunk.Row + slots.Length - 1, chunk.List) : chunk);
            return new(Items.RemoveAt(at).InsertRange(at, slots), live, laid: true);
        }

        // The chunks with every one standing at or after row `from` moved by `by` rows. O(live chunks).
        private ImmutableList<(int Row, @this List)> Moved(int from, int by)
            => _live.IsEmpty ? _live : _live.ConvertAll(chunk => chunk.Row >= from ? (chunk.Row + by, chunk.List) : chunk);
    }
}
