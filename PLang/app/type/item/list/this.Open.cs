using System.Collections.Immutable;

namespace app.type.item.list;

public partial class @this
{
    /// <summary>Rows that are read as they are asked for: up to a position for whoever asks for one, all of them for
    /// whoever asks for all or how many. A row that is read is kept, and never read again; two that ask at once share the
    /// one reading. What stops the reading is thrown to whoever asks for a row past the ones that were read. None of them
    /// is a chunk.</summary>
    private protected sealed class Open : Held
    {
        private readonly Lock _gate = new();
        // where the next row is read; null when they are all read
        private IEnumerator<object?>? _source;
        // the rows read, the first _count of _rows: written under the lock, the count last, so a row counted is there
        private volatile object?[] _rows = [];
        private volatile int _count;
        // all of them, once a change has asked for them as it takes them; _rows is emptied after, so a row is kept once
        private ImmutableList<object?>? _all;

        /// <summary>The rows <paramref name="source"/> gives, none read yet.</summary>
        public Open(IEnumerator<object?> source) : base(ImmutableList<object?>.Empty) => _source = source;

        public override object? this[int row]
        {
            get
            {
                if (!Has(row)) throw new ArgumentOutOfRangeException(nameof(row));
                var rows = _rows;
                return row < rows.Length ? rows[row] : _all![row];
            }
        }

        /// <summary>Whether there is a row at <paramref name="row"/>: the rows up to it are read.</summary>
        public override bool Has(int row) => row < _count || Read(row);

        public override bool IsEmpty => !Has(0);

        public override int Count
        {
            get
            {
                Read(int.MaxValue);
                return _count;
            }
        }

        public override int Known => Volatile.Read(ref _source) == null ? _count : -1;

        public override ImmutableList<object?> Items
        {
            get
            {
                Read(int.MaxValue);
                lock (_gate)
                {
                    if (_all != null) return _all;
                    _all = ImmutableList.Create(_rows);
                    _rows = [];
                    return _all;
                }
            }
        }

        public override Walk GetEnumerator() => new(this);

        // Reads on until there is a row at `row`; false when the rows end before it.
        private bool Read(int row)
        {
            if (Volatile.Read(ref _source) == null) return row < _count;
            lock (_gate)
            {
                while (_count <= row && _source is { } source)
                {
                    if (source.MoveNext())
                    {
                        if (_count == _rows.Length)
                        {
                            var more = new object?[Math.Max(4, _count * 2)];
                            _rows.CopyTo(more, 0);
                            _rows = more;
                        }
                        _rows[_count] = source.Current;
                        _count++;
                        continue;
                    }
                    // as long as they are many, and nothing held of where they came from
                    if (_count < _rows.Length) _rows = _rows[.._count];
                    Volatile.Write(ref _source, null);
                    source.Dispose();
                }
                return row < _count;
            }
        }
    }
}
