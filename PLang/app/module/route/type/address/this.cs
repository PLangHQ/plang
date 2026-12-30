using app.Attributes;

namespace app.module.route.type.address;

/// <summary>
/// PLang <c>route.address</c> value — an address a web server answers, as the step writes it
/// (<c>/product/%id%(number)</c>). It names what a request holds: a <c>%name%</c> in it is a value of the request, made
/// when one comes, so it is a name (<c>IName</c>) and the step that writes it reads no variable.
/// </summary>
[PlangType("route.address")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>,
    global::app.type.item.variable.IName
{
    /// <summary>A route's option holds one: no step names it as a type, and <c>address</c> stays a program's own word.</summary>
    public static bool Internal => true;

    /// <summary>The address as written, each <c>%name%</c> and the type after it with it.</summary>
    [Out, Store] public string Text { get; }

    internal @this(string text, global::app.type.@this type) : base(type) => Text = text;

    /// <summary>The address the step means, asked in <paramref name="context"/>: one that is a variable whole
    /// (<c>add route %page.url%</c>) is what the variable holds, read now; any other is itself. A variable that isn't
    /// there is the step's missing variable.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this<@this>> Named(global::app.actor.context.@this context)
    {
        if (new global::app.type.item.variable.parser.@this(Text, context.App.type.list).Read(0) is not { } variable
            || variable.Text.Length != Text.Length) return context.Ok(this);
        if (await variable.Missing(context) is { } missing) return context.Error<@this>(missing);
        var held = await variable.Start(context);
        if (!held.Success) return global::app.data.@this<@this>.From(held);
        // what it holds is the address itself, never the name of another variable
        return await held.Value() is global::app.type.item.text.@this or @this
            ? context.Ok(new @this(held.Peek().ToString()!, Type))
            : context.Error<@this>(new global::app.error.@this($"{Text} holds no address: an address is a text that begins with /", "AddressRefused", 400));
    }

    /// <summary>Its names, read among <paramref name="types"/>; refused, thrown, when it is no address.</summary>
    internal segment.list.@this Segment(global::app.type.list.@this types) => new(Text, types);

    public override string ToString() => Text;

    /// <summary>An address writes its text — read back the same.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w) { w.String(Text); return default; }

    /// <summary>An address passes through; a text is one as it stands.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this address) return address;
        if (global::app.type.item.text.@this.Create(raw, null, data) is not { } text) return null;
        return new @this(text.ToString(), type ?? data.Context.App.type.list[typeof(@this)]);
    }
}
