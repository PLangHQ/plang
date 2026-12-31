using System.Text;
using File = app.type.item.path.file.@this;
using PathHelper = app.Utils.PathHelper;
using Place = app.type.item.path.file.place.@this;
using Verb = app.type.item.path.verb;

namespace app.module.db.code.sqlite.folder;

/// <summary>
/// Where the database of a data source lies: the file it says, else <c>data.sqlite</c> in a folder of its own among the app's
/// stores, one folder in the next for each part of its name. A part is written in small letters, digits, <c>_</c> and
/// <c>-</c>, and any other character by its code, so no two values have one folder, on a disk that tells capitals or not.
/// </summary>
internal sealed class @this
{
    // the longest a folder's name may be, in bytes, on the disks there are
    private const int Most = 255;

    private const string Name = "data.sqlite";

    // a name Windows has for a device, whatever folder it is in
    private readonly string[] _device = ["con", "prn", "aux", "nul", "com", "lpt"];

    private readonly source.@this _source;
    private readonly File _home;
    private readonly List<string> _part;

    /// <summary>The folder of <paramref name="source"/>. A part whose folder can't be named is thrown, as an
    /// <see cref="global::app.error.AppException"/>.</summary>
    internal @this(source.@this source)
    {
        _source = source;
        _home = source.App.filesystem.store.Combine(".db");
        if (source.Path is { } path)
        {
            _part = [];
            File = path as File ?? throw new global::app.error.AppException(new Error(
                $"The path of the data source {source}, {path}, is no file, and SQLite has its database in one.", "DataSourcePathRefused", 400));
            return;
        }
        _part = [.. source.Part.Select(Written)];
        File = _part.Aggregate(_home, (folder, part) => folder.Combine(part)).Combine(Name);
    }

    /// <summary>Its file, as it is asked for.</summary>
    internal File File { get; }

    // `part` as a folder's name
    private string Written(string part)
    {
        var name = new StringBuilder();
        byte[] bytes;
        try { bytes = new UTF8Encoding(false, throwOnInvalidBytes: true).GetBytes(part); }
        catch (EncoderFallbackException) { throw Unnamed("holds half a character"); }
        var isDevice = Array.Exists(_device, each => part == each || part.Length == 4 && char.IsAsciiDigit(part[3]) && part.StartsWith(each, StringComparison.Ordinal));
        foreach (var each in bytes)
            if (!(isDevice && name.Length == 0) && (char.IsAsciiLetterLower((char)each) || char.IsAsciiDigit((char)each) || each is (byte)'_' or (byte)'-'))
                name.Append((char)each);
            else name.Append('~').Append(each.ToString("x2"));
        return name.Length <= Most ? name.ToString() : throw Unnamed("is too long for a folder's name");
    }

    /// <summary>Why no permission opens its file, when a step said it: it is in an app's stores. Null for any other.</summary>
    internal Error? Refused => _source.Path != null && File.Location(_source.App.filesystem) is { } place && place.IsStore(_source.App.filesystem)
        ? new global::app.error.StoreDenied(place, Verb.write) : null;

    private global::app.error.AppException Unnamed(string why)
        => new(new Error($"A part in the name of the data source {_source} {why}.", "DataSourceValueRefused", 400));

    /// <summary>
    /// The place of its file, once the gate says yes to writing there. A file a step said is asked about as any step's is, each
    /// time, for <paramref name="context"/>. The app's own is the app's to open, and only where its name says: a folder on the
    /// way that is a link would be another database's. What stops it is thrown.
    /// </summary>
    internal async Task<Place> Place(actor.context.@this context)
    {
        var answer = await File.Authorize(Verb.write, _source.Path != null ? context : _source.App.actor.list.System.Context);
        if (!answer.Success || answer.Exits)
            throw new global::app.error.AppException(answer.Error ?? new Error(
                $"The database at {File} needs a permission, and the question for it waits for its answer.", "PermissionDenied", 403));
        var place = (Place)answer.Peek();
        if (_source.Path != null) return place;
        var home = _home.Location(_source.App.filesystem);
        if (home == null || place.Absolute != PathHelper.Combine([home.Absolute, .. _part, Name]))
            throw new global::app.error.AppException(new Error(
                $"The database of the data source {_source} isn't where its name says: {File} leads to another place, through a link. It isn't opened.", "DatabaseLinked", 403));
        return place;
    }

    /// <summary>Stops, with a throw, when the file a step said isn't there and one is, or a folder on the way to it, that differs
    /// from it in capital letters alone: that one was meant, and a disk that tells them apart would get a second. The names
    /// among the app's stores are plang's own.</summary>
    internal async Task Look(actor.context.@this context)
    {
        if (_source.Path == null || await IsThere(File)) return;
        var entry = global::app.type.item.path.Entry.file;
        for (var at = File; at.Parent is File parent && !ReferenceEquals(parent, at); (at, entry) = (parent, global::app.type.item.path.Entry.folder))
        {
            if (!await IsThere(parent)) continue;
            var listed = await parent.List("*", recursive: false, context, entry);
            if (!listed.Success || listed.Exits) return;
            if ((await listed.Value())!.Items().FirstOrDefault(each => each.Name.ToString() is var name && name != at.Name.ToString()
                    && string.Equals(name, at.Name.ToString(), StringComparison.OrdinalIgnoreCase)) is { } other)
                throw new global::app.error.AppException(new Error(
                    $"There is no {at}, and there is {other}: the path of a database is in small letters. Rename it to {at.Name}.", "DatabaseCapital", 409));
            return;
        }

        async Task<bool> IsThere(File file) => (await file.Exists(context)).ToBoolean();
    }
}
