using SQLitePCL;
using Place = app.type.item.path.file.place.@this;
using Verb = app.type.item.path.verb;

namespace app.module.db.code.sqlite.medium;

/// <summary>
/// A database in a file, at the place the gate said yes to writing: SQLite writes beside it when it only reads too. It is
/// opened without leave to make it, so only <see cref="Make"/> does.
/// </summary>
internal sealed class @file : @this
{
    private readonly Place _place;
    private readonly actor.context.@this _context;
    // the file and the ones SQLite opens by name beside it, once the gate said yes to all of them
    private IReadOnlyList<Place>? _all;

    internal @file(Place place, actor.context.@this context)
    {
        if (place.Verb != Verb.write) throw new ArgumentException("a database is opened where the gate allowed a write", nameof(place));
        _place = place;
        _context = context;
    }

    internal override bool IsJournaled => true;

    internal override async ValueTask<sqlite3> Open() => Open(await All(), raw.SQLITE_OPEN_READWRITE);

    /// <summary>The file, empty, and its folder; a folder made for it is its owner's alone (0700), which covers what
    /// SQLite puts beside it. One that is there is left as it is.</summary>
    internal override async Task Make()
    {
        var all = await All();
        if (_place.Written.Parent is filepath folder)
        {
            var exists = await folder.Exists(_context);
            Allowed(exists);
            if (!exists.ToBoolean())
            {
                Allowed(await folder.Mkdir(_context));
                Allowed(await folder.Mode((System.IO.UnixFileMode)0b111_000_000, _context));
            }
        }
        // SQLite makes the file as it opens it, so two that make it at once open the one
        raw.sqlite3_close_v2(Open(all, raw.SQLITE_OPEN_READWRITE | raw.SQLITE_OPEN_CREATE));
    }

    // Opened: SQLite opens each by its name, so they are looked at last of all, right before it does
    private sqlite3 Open(IReadOnlyList<Place> all, int flags)
    {
        foreach (var place in all) _context.Filesystem.Look(place);
        return Open(_place.Absolute, flags);
    }

    private protected override Error Failed(int code) => (code & 0xff) == raw.SQLITE_CANTOPEN
        ? new Error($"There is no database at {_place.Written}, or its file can't be opened.", "DatabaseMissing", 404)
        : base.Failed(code);

    // The file, and the three more SQLite opens by name beside it, where the file itself is: each asked about once.
    private async ValueTask<IReadOnlyList<Place>> All()
    {
        if (_all != null) return _all;
        List<Place> places = [_place];
        foreach (var suffix in new[] { "-wal", "-shm", "-journal" })
        {
            var answer = await _place.At(_place.Absolute + suffix).Authorize(Verb.write, _context);
            Allowed(answer);
            places.Add((Place)answer.Peek());
        }
        return _all = places;
    }

    // Goes on when the answer is a yes; a refusal stops, and so does a question that still waits for its answer.
    private void Allowed(data.@this answer)
    {
        if (answer.Success && !answer.Exits) return;
        throw new global::app.error.AppException(answer.Error ?? new Error(
            $"The database at {_place.Written} needs a permission, and the question for it waits for its answer.", "PermissionDenied", 403));
    }
}
