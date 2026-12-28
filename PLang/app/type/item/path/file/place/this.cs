using File = global::app.type.item.path.file.@this;
using Verb = global::app.type.item.path.verb;

namespace app.type.item.path.file.place;

/// <summary>
/// A place on the disk the gate said yes to: where the OS landed for a path when it was judged, each link on the way
/// followed. Made by the gate and, for an entry under it, by itself (<see cref="Under"/>). That it was judged says nothing
/// of the disk since. Anyone's filesystem is handed one; none can make one.
/// </summary>
public sealed class @this : File
{
    internal @this(File at, File written, Verb verb) : base(at.Absolute, at.Type)
    {
        Raw = at.Raw;
        Written = written;
        Verb = verb;
    }

    /// <summary>The path as it was asked for. What goes by its name (a program, a device) is opened by it.</summary>
    internal File Written { get; }

    /// <summary>What the gate allowed here.</summary>
    internal Verb Verb { get; }

    /// <summary>What a touch of this place is stopped with when it is no longer where it was judged.</summary>
    internal global::app.error.@this Moved
        => new($"{Written.Raw} no longer leads where it did when it was allowed: a link on the way there was changed since, so it is stopped",
            "PlaceMoved", 403);

    /// <summary>A path derived from this one is a path to ask about, never a place, and of the kind this was asked as.</summary>
    internal override File At(string absolute, string? raw = null) => Written.At(absolute, raw);

    /// <summary>The place at <paramref name="at"/>, where an entry of this folder lands or is, covered by the same yes for
    /// the same verb; null when it isn't under this place or is in an app's stores, and then the gate is asked.</summary>
    internal @this? Under(File at, filesystem.@this filesystem)
        => at.IsUnder(this).Value && !at.IsStore(filesystem) ? new(at, at, Verb) : null;

    /// <summary>What this folder holds: its files and links, and, with <paramref name="subfolder"/>, its folders with all
    /// under them, a folder before what it holds. A link is an entry of its own with what it says, wherever it leads, and
    /// never gone into; nor is a folder this place's yes doesn't cover, which is an entry to ask about.</summary>
    internal IEnumerable<(File Entry, string? Link, bool IsFolder)> Tree(filesystem.@this filesystem, bool subfolder = true)
    {
        foreach (var entry in filesystem.List(this, "*", recursive: false).ToList())
        {
            var link = filesystem.Link(entry);
            var isFolder = link == null && !filesystem.IsFile(entry);
            if (isFolder && !subfolder) continue;
            yield return (entry, link, isFolder);
            if (!isFolder || Under(entry, filesystem) is not { } folder) continue;
            foreach (var under in folder.Tree(filesystem)) yield return under;
        }
    }
}
