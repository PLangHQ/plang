namespace app.module.route.type.address.segment.value;

/// <summary>A value in an address — <c>%id%(number)</c>: it takes a name its type can be made from, and gives it under its
/// own name. One with no type is a text, which takes any.</summary>
internal sealed class @this(string name, global::app.type.@this type) : segment.@this
{
    /// <summary>The name the goal reads it by.</summary>
    internal string Name => name;

    // a text takes what any other type does, so it is asked last
    private bool IsText => type.Name == "text";

    internal override int Rank => IsText ? 2 : 1;

    internal override bool Takes(string text, List<global::app.data.@this> given, global::app.actor.context.@this context)
    {
        // read by the type, whose refusal is only that the address isn't this one
        var asked = new global::app.data.@this(name, null, context: context);
        global::app.type.item.@this? value;
        try { value = type.Make(text, asked); }
        catch (global::app.error.AppException) { return false; }
        if (value is null || !asked.Success || IsEndless(value)) return false;
        given.Add(new global::app.data.@this(name, value, context: context));
        return true;
    }

    // A number no other kind holds is as long as whoever sent it likes, and so is the work of counting with it.
    private static bool IsEndless(global::app.type.item.@this value)
        => value is global::app.type.item.number.@this number
           && (number.Kind.Names("biginteger") || !double.IsFinite(number.ToDouble()));

    internal override bool IsSame(segment.@this other) => other is @this value && value.Type.Equals(type);

    private global::app.type.@this Type => type;
}
