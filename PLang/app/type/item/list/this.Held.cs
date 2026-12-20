using System.Collections.Immutable;

namespace app.type.item.list;

public partial class @this
{
    /// <summary>A list's rows with what is known of them from their birth: how many are chunks, how many elements they
    /// hold outside the chunks over a program's structure, and those chunks' lists — a chunk over a value never grows,
    /// so its count is known when it joins; one over a structure grows where it stands, so it is asked at a read. The
    /// rows never change: an edit answers new rows, swapped in whole (one swap, so a reader never sees rows with
    /// another's facts).</summary>
    private protected sealed class Held
    {
        /// <summary>The rows, in order.</summary>
        public ImmutableList<object?> Items { get; }

        /// <summary>How many rows are chunks. O(1).</summary>
        public int Chunks { get; }

        // the elements outside the chunks over a structure
        private readonly int _known;

        // the chunks over a structure, by their lists
        private readonly ImmutableList<@this> _live;

        private Held(ImmutableList<object?> items, int chunks, int known, ImmutableList<@this> live)
        {
            Items = items;
            Chunks = chunks;
            _known = known;
            _live = live;
        }

        /// <summary>Rows holding no chunk, each one element. O(1).</summary>
        public Held(ImmutableList<object?> items) : this(items, 0, items.Count, ImmutableList<@this>.Empty) { }

        /// <summary><paramref name="items"/> as <paramref name="like"/>'s rows are, row for row (their copies, their
        /// clones): every fact the same. O(1).</summary>
        public Held(ImmutableList<object?> items, Held like) : this(items, like.Chunks, like._known, like._live) { }

        /// <summary>The element count. O(1); with chunks over a structure, each asked its own.</summary>
        public int Count
        {
            get
            {
                var count = _known;
                foreach (var list in _live) count += list.CountRaw;
                return count;
            }
        }

        /// <summary>The rows with <paramref name="row"/> at the end. O(log n).</summary>
        public Held Add(object? row) => Insert(Items.Count, row);

        /// <summary>The rows with <paramref name="row"/> at row <paramref name="at"/>: a chunk joins with its count
        /// when it is over a value, as a live chunk when over a structure; any other row is one element. O(log n).</summary>
        public Held Insert(int at, object? row)
        {
            var items = Items.Insert(at, row);
            if (row is not Chunk { List: var list }) return new(items, Chunks, _known + 1, _live);
            return list.Grows
                ? new(items, Chunks + 1, _known, _live.Add(list))
                : new(items, Chunks + 1, _known + list.CountRaw, _live);
        }

        /// <summary>The rows without the one-element row at <paramref name="at"/> (a chunk is laid out before an edit
        /// reaches inside it). O(log n).</summary>
        public Held RemoveAt(int at) => new(Items.RemoveAt(at), Chunks, _known - 1, _live);

        /// <summary>The rows with the one-element row at <paramref name="at"/> become <paramref name="row"/>. O(log n).</summary>
        public Held SetItem(int at, object? row) => new(Items.SetItem(at, row), Chunks, _known, _live);

        /// <summary>The rows with the chunk at <paramref name="at"/> over <paramref name="inner"/> laid out as its
        /// elements, a row each: what it holds now is counted as the rows' own. O(its count).</summary>
        public Held Unfold(int at, @this inner)
        {
            var slots = inner.Slots().ToArray();
            var items = Items.RemoveAt(at).InsertRange(at, slots);
            return inner.Grows
                ? new(items, Chunks - 1, _known + slots.Length, _live.Remove(inner))
                : new(items, Chunks - 1, _known, _live);
        }
    }
}
