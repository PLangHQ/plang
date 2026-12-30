using Part = app.module.db.source.name.part.@this;

namespace app.module.db.source.name;

/// <summary>
/// The name of a data source, as a step writes it: its parts, with a slash between them, each written out or a variable that
/// is a part of its own (<c>users/%user.id%</c>). It is a name and never a value: nothing in it is opened where the step is
/// read, since a data source's name says which variable a part is.
/// </summary>
[global::app.Attributes.PlangType("db.name")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, global::app.type.item.variable.IName
{
    public static string Shape => "string";

    /// <summary>plang keeps it for itself: no step names it as a type.</summary>
    public static bool Internal => true;

    /// <summary>The name as it is written.</summary>
    [Out, Store] public string Text { get; }

    /// <summary>Its parts, in their order.</summary>
    internal IReadOnlyList<Part> Part { get; }

    /// <summary><paramref name="text"/> read as a name. One that is no name is thrown, as an
    /// <see cref="global::app.error.AppException"/>: a name is read where no answer can be given.</summary>
    internal @this(string text, global::app.type.list.@this type) : base(type[typeof(@this)])
    {
        Text = text.Trim();
        var part = new List<Part>();
        var parser = new global::app.type.item.variable.parser.@this(Text, type);
        for (var at = 0; ; at++)
        {
            var variable = at < Text.Length && Text[at] == '%' ? parser.Read(at) : null;
            var end = variable != null ? at + variable.Text.Length : Text.IndexOf('/', at) is >= 0 and var slash ? slash : Text.Length;
            var written = Text[at..end];
            if (end < Text.Length && Text[end] != '/' || variable == null && written.Contains('%'))
                throw Refused($"a variable is a part of its own, between slashes (users/%id%), so that no two values give one name");
            if (written is "" or "." or "..")
                throw Refused($"{(written == "" ? "a part of it is empty" : $"'{written}' is no part of a name")}");
            part.Add(new(written, variable));
            if (end == Text.Length) break;
            at = end;
        }
        Part = part;
    }

    /// <summary>The name whose parts are <paramref name="part"/>, each written out: a value is a part whatever is in it.</summary>
    internal @this(IReadOnlyList<string> part, global::app.type.list.@this type) : base(type[typeof(@this)])
    {
        Text = string.Join('/', part);
        Part = [.. part.Select(each => new Part(each, null))];
    }

    private global::app.error.AppException Refused(string why)
        => new(new Error($"'{Text}' is no name of a data source: {why}.", "DataSourceNameRefused", 400));

    /// <summary>What it is kept under: its written parts in lower case, and a <c>%</c> where a variable is.</summary>
    internal string Key => string.Join('/', Part.Select(part => part.Key));

    /// <summary>Whether <paramref name="name"/>, as a step says it, is one of this one's: written parts are the same in any
    /// case, and where this one has a variable the step has a value, in a variable or written out.</summary>
    internal bool Has(@this name) => Part.Count == name.Part.Count && Part.Zip(name.Part).All(each => each.First.Has(each.Second));

    /// <summary>Whether some name could be this one's and <paramref name="name"/>'s too.</summary>
    internal bool Meets(@this name)
        => Part.Count == name.Part.Count && Part.Zip(name.Part).All(each => each.First.Has(each.Second) || each.Second.Has(each.First));

    /// <summary>The parts of <paramref name="name"/>, one of this one's, with their values as they are now for
    /// <paramref name="context"/>: a value is one part, whatever is in it. One that is no value for a name is thrown.</summary>
    internal async ValueTask<IReadOnlyList<string>> Value(@this name, actor.context.@this context)
    {
        var value = new string[Part.Count];
        for (var i = 0; i < value.Length; i++)
            value[i] = Part[i].IsVariable ? await name.Part[i].Value(context) : Part[i].Key;
        return value;
    }

    public override bool IsLeaf => true;

    internal override object? Clr(System.Type target) => ClrConvert(Text, target);

    public override string ToString() => Text;

    protected internal override ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.String(Text);
        return default;
    }

    /// <summary>A name passes through, and a text is read as one; one that is no name says why.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, data.@this data)
    {
        if (raw is @this name) return name;
        try
        {
            if ((raw as string ?? (raw as global::app.type.item.@this)?.RawText) is { } text) return new @this(text, data.Context.App.type.list);
            data.Fail(new Error($"%{data.Name}% holds no name of a data source.", "DataSourceNameRefused", 400));
        }
        catch (global::app.error.AppException refused) { data.Fail(refused.Error); }
        return null;
    }
}
