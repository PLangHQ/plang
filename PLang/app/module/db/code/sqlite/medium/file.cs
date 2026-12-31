using SQLitePCL;
using Place = app.type.item.path.file.place.@this;
using Verb = app.type.item.path.verb;

namespace app.module.db.code.sqlite.medium;

/// <summary>
/// A database in a file, at the place the gate said yes to writing: SQLite writes beside it when it only reads too. It is
/// opened without leave to make it, so only <see cref="Make"/> does. Where the file is the app's own, what it does to the disk
/// it does as the app that asks, not as the actor whose step it is; a file a step said, as that step.
/// </summary>
internal sealed class @file : @this
{
    private readonly Place _place;
    // the file and the ones SQLite opens by name beside it, once the gate said yes to all of them
    private IReadOnlyList<Place>? _all;
    // whether the file was opened once
    private volatile bool _isThere;
    private readonly bool _isSaid;
    private readonly Lock _gate = new();
    // SQLite's first connection to the file, which runs no statement, so it has the time whatever the others do: it is only
    // asked whether the file is still the one at its name
    private sqlite3? _connection;

    /// <summary>The database at <paramref name="place"/>, the app's own unless it <paramref name="isSaid"/> by a step.</summary>
    internal @file(Place place, bool isSaid)
    {
        if (place.Verb != Verb.write) throw new ArgumentException("a database is opened where the gate allowed a write", nameof(place));
        _place = place;
        _isSaid = isSaid;
    }

    internal override bool IsJournaled => true;

    internal override bool IsKept => true;

    internal override bool IsKnown => _isThere;

    // who asks the disk for what `context`'s step needs
    private actor.context.@this Asker(actor.context.@this context) => _isSaid ? context : context.App.actor.list.System.Context;

    /// <summary>A connection to the file the others have open. It has the file and nothing beside it before it runs something,
    /// and by then it is known that the file is that one: another one's journal is never read into it.</summary>
    internal override async ValueTask<sqlite3> Open(actor.context.@this context)
    {
        var asker = Asker(context);
        Look(await All(asker), asker);
        Connect(raw.SQLITE_OPEN_READWRITE);
        var handle = Open(_place.Absolute, raw.SQLITE_OPEN_READWRITE);
        if (!IsMoved) return handle;
        raw.sqlite3_close_v2(handle);
        throw new global::app.error.AppException(Moved);
    }

    // The connection that is only asked, opened when there is none.
    private void Connect(int flags)
    {
        lock (_gate)
        {
            if (_connection != null) return;
            _connection = Open(_place.Absolute, flags);
            // no memory put aside for statements it never runs
            raw.sqlite3_db_config(_connection, raw.SQLITE_DBCONFIG_LOOKASIDE, IntPtr.Zero, 0, 0);
            _isThere = true;
        }
    }

    // SQLite's number (SQLITE_FCNTL_HAS_MOVED) for the question whether the file it has open isn't the one at that name any
    // more. The package that brings SQLite has no method that asks it.
    private const int HasMoved = 20;

    [System.Runtime.InteropServices.DllImport("e_sqlite3")]
    private static extern int sqlite3_file_control(sqlite3 handle, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string database, int code, out int answer);

    /// <summary>Whether the file was deleted, or has another in its place, since it was opened. SQLite has no answer where a file
    /// that is open can't be moved: then it hasn't.</summary>
    internal override bool IsMoved
    {
        get
        {
            lock (_gate)
                return _connection != null && sqlite3_file_control(_connection, "main", HasMoved, out var isMoved) == raw.SQLITE_OK && isMoved != 0;
        }
    }

    internal override void Close()
    {
        lock (_gate)
        {
            if (_connection != null) raw.sqlite3_close_v2(_connection);
            _connection = null;
        }
    }

    /// <summary>Whether the file is there. Once it was opened it isn't asked about again: a write finds out when it is gone, and
    /// so does whoever opens a connection.</summary>
    internal override async ValueTask<bool> IsThere(actor.context.@this context)
    {
        if (_isThere) return true;
        var exists = await _place.Exists(Asker(context));
        Allowed(exists);
        return exists.ToBoolean();
    }

    /// <summary>The file, empty, and its folder; a folder made for it is its owner's alone (0700), which covers what
    /// SQLite puts beside it. One that is there is left as it is.</summary>
    internal override async Task Make(actor.context.@this context)
    {
        if (await IsThere(context)) return;
        var asker = Asker(context);
        var all = await All(asker);
        if (_place.Written.Parent is filepath folder)
        {
            var exists = await folder.Exists(asker);
            Allowed(exists);
            if (!exists.ToBoolean())
            {
                Allowed(await folder.Mkdir(asker));
                Allowed(await folder.Mode((System.IO.UnixFileMode)0b111_000_000, asker));
            }
        }
        Look(all, asker);
        // SQLite makes the file as it opens it, so two that make it at once open the one
        Connect(raw.SQLITE_OPEN_READWRITE | raw.SQLITE_OPEN_CREATE);
    }

    // SQLite opens each of `all` by its name, so they are looked at last of all, right before it does
    private void Look(IReadOnlyList<Place> all, actor.context.@this context)
    {
        foreach (var place in all) context.Filesystem.Look(place);
    }

    private protected override Error Failed(int code) => (code & 0xff) == raw.SQLITE_CANTOPEN
        ? new Error($"There is no database at {_place.Written}, or its file can't be opened.", "DatabaseMissing", 404)
        : base.Failed(code);

    // what SQLite writes after the file's name for each of the three more it has beside it
    private readonly string[] _suffix = ["-wal", "-shm", "-journal"];

    // The file, and the three more SQLite opens by name beside it, where the file itself is: each asked about once.
    private async ValueTask<IReadOnlyList<Place>> All(actor.context.@this context)
    {
        if (_all != null) return _all;
        List<Place> places = [_place];
        foreach (var suffix in _suffix) places.Add(await Place(suffix, Verb.write, context));
        return _all = places;
    }

    // The place of the file whose name is the database's and `suffix`, once the gate said yes to `verb`. One that is a link to
    // somewhere else is refused, wherever it leads: that is another's.
    private async ValueTask<Place> Place(string suffix, Verb verb, actor.context.@this context)
    {
        var answer = await _place.At(_place.Absolute + suffix).Authorize(verb, context);
        Allowed(answer);
        var place = (Place)answer.Peek();
        return place.Absolute == _place.Absolute + suffix ? place : throw new global::app.error.AppException(new Error(
            $"The file {place.Written} of the database is a link to another place, or a folder on the way to it is: it isn't used.", "DatabaseLinked", 403));
    }

    /// <summary>Goes on when each of its files may be deleted.</summary>
    internal override async Task May(actor.context.@this context)
    {
        foreach (var suffix in _suffix.Append("")) await Place(suffix, Verb.delete, Asker(context));
    }

    /// <summary>Deletes its files, the database's own last, so that a new one never has an old journal beside it, and where the
    /// app says where it lies, its folder too, unless there is something else in it. The first that can't be deleted stops
    /// it.</summary>
    internal override async Task Remove(actor.context.@this context)
    {
        var asker = Asker(context);
        foreach (var suffix in _suffix.Append(""))
        {
            var place = await Place(suffix, Verb.delete, asker);
            var deleted = await place.Written.Delete(false, asker);
            if (deleted is { Success: false, Error.Key: "NotFound" }) continue;
            if (!deleted.Success) throw new global::app.error.AppException(new Error(
                $"The database at {_place.Written} isn't deleted, or not all of it: {place.Written} can't be.", "DatabaseNotDeleted", 500) { list = [deleted.Error!] });
        }
        // one that stays has something in it, or is empty and harms nobody
        if (!_isSaid && _place.Written.Parent is filepath folder) await folder.Delete(false, asker);
    }

    // Goes on when the answer is a yes; a refusal stops, and so does a question that still waits for its answer.
    private void Allowed(data.@this answer)
    {
        if (answer.Success && !answer.Exits) return;
        throw new global::app.error.AppException(answer.Error ?? new Error(
            $"The database at {_place.Written} needs a permission, and the question for it waits for its answer.", "PermissionDenied", 403));
    }
}
