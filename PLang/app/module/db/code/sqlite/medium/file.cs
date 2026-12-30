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
    // whether the file was there once
    private volatile bool _isThere;
    private readonly bool _isSaid;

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

    internal override async ValueTask<sqlite3> Open(actor.context.@this context)
        => Open(await All(Asker(context)), raw.SQLITE_OPEN_READWRITE, Asker(context));

    /// <summary>Whether the file is there. Once it was, it isn't asked about again: a write finds out when it is gone, and so
    /// does a connection that can't be opened.</summary>
    internal override async ValueTask<bool> IsThere(actor.context.@this context) => _isThere || (_isThere = await Exists(context));

    internal override async ValueTask<bool> IsGone(actor.context.@this context) => _isThere && !await Exists(context);

    private async ValueTask<bool> Exists(actor.context.@this context)
    {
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
        // SQLite makes the file as it opens it, so two that make it at once open the one
        raw.sqlite3_close_v2(Open(all, raw.SQLITE_OPEN_READWRITE | raw.SQLITE_OPEN_CREATE, asker));
    }

    // Opened: SQLite opens each by its name, so they are looked at last of all, right before it does
    private sqlite3 Open(IReadOnlyList<Place> all, int flags, actor.context.@this context)
    {
        foreach (var place in all) context.Filesystem.Look(place);
        return Open(_place.Absolute, flags);
    }

    private protected override Error Failed(int code) => (code & 0xff) == raw.SQLITE_CANTOPEN
        ? new Error($"There is no database at {_place.Written}, or its file can't be opened.", "DatabaseMissing", 404)
        : base.Failed(code);

    // The file, and the three more SQLite opens by name beside it, where the file itself is: each asked about once. One
    // that is a link to somewhere else is refused, wherever it leads: SQLite would write there.
    private async ValueTask<IReadOnlyList<Place>> All(actor.context.@this context)
    {
        if (_all != null) return _all;
        List<Place> places = [_place];
        foreach (var suffix in new[] { "-wal", "-shm", "-journal" })
        {
            var answer = await _place.At(_place.Absolute + suffix).Authorize(Verb.write, context);
            Allowed(answer);
            var place = (Place)answer.Peek();
            if (place.Absolute != _place.Absolute + suffix)
                throw new global::app.error.AppException(new Error(
                    $"The file {place.Written} beside the database is a link to another place, and the database writes in it: it isn't opened.",
                    "DatabaseLinked", 403));
            places.Add(place);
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
