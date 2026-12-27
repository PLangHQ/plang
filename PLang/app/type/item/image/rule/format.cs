namespace app.type.item.image.rule;

/// <summary>An image is made of its own bytes, or of a text's read as base64 or a data url. A text is never a file's name
/// here: whoever sent it would have the app's own file. The bytes say which kind of image it is.</summary>
internal sealed class format : global::app.type.rule.@this
{
    internal override string Word => "format";

    internal override bool Reads => true;

    /// <summary>Every one says the same: which image is the type's to say.</summary>
    public override bool Equals(object? other) => other is format;

    public override int GetHashCode() => typeof(format).GetHashCode();

    internal override item.@this? From(item.@this sent, global::app.type.@this type, global::app.type.schema.make.@this make)
    {
        var content = sent is text.@this { RawText: { } characters } ? Read(characters, make.Context)
            : sent is image.@this or base64.@this or binary.@this ? sent : null;
        if (content != null && make.Of(type, content) is { } made && (type.kind.IsEmpty || made.Type.kind.Name == type.kind.Name)) return made;
        make.Tell(this, "must be " + global::app.type.schema.field.@this.Must(type));
        return null;
    }

    private base64.@this? Read(string characters, global::app.actor.context.@this context)
    {
        try { return base64.@this.Parse(characters, context.App.type.list["base64"], context); }
        catch (System.FormatException) { return null; }
    }
}
