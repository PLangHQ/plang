using database = app.module.db.code.sqlite.@this;

namespace app.module.db.code.sqlite.list;

/// <summary>
/// The databases that are open, each by its name. The server's memory decides how many stay so: when less than a fifth of it is
/// free, one that was used longest ago and that nobody is using is closed for each that is opened, and a program may say the
/// most there are to be. One in memory is there as long as its test, and is never among those that go.
/// </summary>
internal sealed class @this : IDisposable
{
    // How many databases in files may be open with nothing asked about memory, and how many that are to go one look finds.
    private const int Few = 64;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, database> _database = new();
    // the names of the programs' own databases that were there when they were closed, under `_gate`
    private readonly HashSet<string> _program = [];
    private readonly Lock _gate = new();
    // how many of them may be closed, and how many of those are being closed and are still among the ones that are open; under
    // `_gate`
    private int _count, _closing;
    // how many more are to be closed: somebody was using them all. Changed under `_gate`
    private volatile int _over;
    // the ones that go next, the one used longest ago first, each with when that was; under `_gate`
    private readonly Stack<(database Database, long Used)> _next = new();

    /// <summary>The most that may be open, as the program says; one more is closed when it is opened.</summary>
    internal int Most { get => _most; set => _most = value; }
    private volatile int _most = int.MaxValue;

    /// <summary>The one that is open under <paramref name="name"/>; null when none is.</summary>
    internal database? this[string name] => _database.GetValueOrDefault(name);

    /// <summary>Takes <paramref name="database"/> in, and answers the one there is under its name: another, when somebody was
    /// first.</summary>
    internal database Add(database database)
    {
        lock (_gate)
        {
            var there = _database.GetOrAdd(database.Name, database);
            if (ReferenceEquals(there, database) && database.IsKept) _count++;
            return there;
        }
    }

    /// <summary>Whether the program's own database <paramref name="name"/> was open, and was there.</summary>
    internal bool Had(string name)
    {
        lock (_gate) return _program.Contains(name);
    }

    /// <summary>The program's own database <paramref name="name"/> is made anew: that it was there is forgotten.</summary>
    internal void Renew(string name)
    {
        lock (_gate) _program.Remove(name);
    }

    /// <summary><paramref name="database"/>, whose connections are closed, is no more among the ones that are open, and who waited
    /// for that goes on. That a program's own was there is kept before it goes, so that whoever opens it next is told. Another
    /// that has its name since stays.</summary>
    internal void Forget(database database)
    {
        lock (_gate)
        {
            if (database is { IsProgram: true, IsKnown: true }) _program.Add(database.Name);
            if (_database.TryRemove(new(database.Name, database)) && database.IsKept) _count--;
        }
        database.Dispose();
    }

    /// <summary>A step is done with <paramref name="database"/>. When it opened it, others go for that.</summary>
    internal void Leave(database database)
    {
        if (database.Leave()) Trim(1);
        else Freed();
        // it is only a name somebody read by, with no file: it isn't one that is open, and no other goes for it
        if (!database.IsKnown && database.Shut()) Forget(database);
    }

    /// <summary>Somebody is done with one of them: when more were to go than could, it may.</summary>
    internal void Freed()
    {
        if (_over > 0) Trim(0);
    }

    // Closes the ones that have to go for the `opened` that were opened now. They are chosen under the lock and closed outside it,
    // so nobody waits for that but who asks for one of them. Where too few are free, the rest goes when somebody is done.
    private void Trim(int opened)
    {
        List<database> all = [];
        lock (_gate)
        {
            var count = _count - _closing;
            var free = count > Few ? Free : null;
            // the memory SQLite may keep pages in, for all databases of the process: what it has, and what is free
            if (free is { } bytes) SQLitePCL.raw.sqlite3_soft_heap_limit64(Math.Max(SQLitePCL.raw.sqlite3_memory_used() + Math.Max(bytes, 0), 1));
            // before anybody is looked at, so who is done meanwhile comes here too
            var over = _over = Over(opened, count, free);
            while (all.Count < over && (_next.Count > 0 || Look()))
            {
                var (database, used) = _next.Pop();
                // somebody may have come to it since it was found, and it isn't the one used longest ago then
                if (database.Used == used && database.Shut()) all.Add(database);
            }
            _over = over - all.Count;
            _closing += all.Count;
        }
        foreach (var database in all)
        {
            database.Close();
            Forget(database);
            lock (_gate) _closing--;
        }
    }

    // Finds the ones that go next, under `_gate`: the few used longest ago of those nobody is using. False when somebody uses them
    // all. So most that go cost no look at the others, however many there are.
    private bool Look()
    {
        // the newest of them is first out, for one that is older
        var oldest = new PriorityQueue<database, long>(Few + 1);
        // one at a time, never a copy of all: what the dictionary's own Values is takes its every lock
        foreach (var (_, database) in _database)
        {
            if (!database.IsIdle) continue;
            oldest.Enqueue(database, -database.Used);
            if (oldest.Count > Few) oldest.Dequeue();
        }
        while (oldest.TryDequeue(out var database, out var used)) _next.Push((database, -used));
        return _next.Count > 0;
    }

    // How many of the `count` that are open are to be closed when `opened` were opened now, under `_gate`: those over the most that
    // is said, and past the first few, where nothing is `free`, one for each that was opened. While that isn't known, no more than
    // the few stay.
    private int Over(int opened, int count, long? free)
    {
        var over = Math.Max(count - _most, 0);
        if (count <= Few || free > 0) return over;
        var few = count - Few;
        return Math.Max(over, free == null ? few : Math.Min(_over + opened, few));
    }

    // How many bytes of the memory are free above a fifth of it, less than none when they are used; null while .NET can't say.
    private long? Free
    {
        get
        {
            var memory = GC.GetGCMemoryInfo();
            if (memory.MemoryLoadBytes == 0) return null;
            // .NET cleans harder from nine tenths of the server's memory in use, of the container's where there is one; a fifth
            // is free up to eight of those nine
            return memory.HighMemoryLoadThresholdBytes / 9 * 8 - memory.MemoryLoadBytes;
        }
    }

    public void Dispose()
    {
        foreach (var (_, database) in _database) database.Dispose();
    }

    /// <summary>A test's place among them: <paramref name="database"/>, one in memory, until the test ends.</summary>
    internal sealed class entry : IDisposable
    {
        private readonly @this _list;
        private readonly database _database;

        internal entry(@this list, database database)
        {
            _list = list;
            _database = list.Add(database);
        }

        public void Dispose() => _list.Forget(_database);
    }
}
