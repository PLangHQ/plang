using number = app.type.item.number.@this;

namespace app.module.db.source.set.list;

// inside, since the action db.set has the name two namespaces out
using Set = app.module.db.source.set.@this;

/// <summary>
/// The data sources that were set in one frame, each with its place there, in the order of their places. It lies in the
/// frame's properties, so it is saved with the frame. It never changes: one more makes a new list, and who reads it beside
/// that has the one there was.
/// </summary>
[global::app.Attributes.PlangType("db.set")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    public static string Shape => "list";

    /// <summary>plang keeps it for itself: no step names it as a type.</summary>
    public static bool Internal => true;

    /// <summary>What a frame's properties keep it under.</summary>
    internal const string Key = "db.source";

    private readonly IReadOnlyList<Set> _set;

    /// <summary>With <paramref name="set"/> in it, born holding <paramref name="type"/>.</summary>
    internal @this(IReadOnlyList<Set> set, global::app.type.@this type) : base(type) => _set = set;

    /// <summary>The same with <paramref name="set"/> too, in the place of the one that was said where it is said.</summary>
    internal @this Add(Set set) => new([.. _set.Where(each => !each.Place.SequenceEqual(set.Place)).Append(set)], Type);

    /// <summary>The one that holds at <paramref name="place"/>: the last that is said before it; null when none is.</summary>
    internal Set? At(IReadOnlyList<int> place)
    {
        Set? last = null;
        foreach (var each in _set)
            if (each.IsBefore(place) && (last == null || last.IsBefore(each.Place))) last = each;
        return last;
    }

    public override bool IsLeaf => false;

    /// <summary>A list of what was set, each <c>{part, place}</c>: the values of its name and where it was said.</summary>
    protected internal override ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.BeginArray(_set.Count);
        foreach (var each in _set)
        {
            writer.BeginObject();
            writer.Name("part");
            writer.BeginArray(each.Part.Count);
            foreach (var part in each.Part) writer.String(part);
            writer.EndArray();
            writer.Name("place");
            writer.BeginArray(each.Place.Count);
            foreach (var place in each.Place) writer.Int(place);
            writer.EndArray();
            writer.EndObject();
        }
        writer.EndArray();
        return default;
    }

    /// <summary>One passes through, and what one wrote is read back. A program can write in a frame's properties too, so what
    /// isn't of that form is refused, and the parts are judged as a step's are when the data source is found.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, data.@this data)
    {
        if (raw is @this list) return list;
        var context = data.Context;
        var set = new List<Set>();
        if (raw is global::app.type.item.list.@this rows)
        {
            foreach (var row in rows.Items(context))
                if (row.Peek() is dict its && Items(its, "part") is { } part && Items(its, "place") is { } place
                    && part.TrueForAll(each => each is { RawText: not null }) && place.TrueForAll(each => each is number))
                    set.Add(new([.. part.Select(each => each.RawText!)], [.. place.Select(each => each.Clr<int>())], null));
                else return Refused();
            return new(set, type ?? context.App.type.list[typeof(@this)]);
        }
        return Refused();

        List<global::app.type.item.@this>? Items(dict row, string name)
            => row.Get(name, context)?.Peek() is global::app.type.item.list.@this items ? [.. items.Items(context).Select(each => each.Peek())] : null;

        @this? Refused()
        {
            data.Fail(new Error($"What the call keeps as {Key} isn't what 'set data source' leaves there.", "DataSourceSetRefused", 400));
            return null;
        }
    }
}
