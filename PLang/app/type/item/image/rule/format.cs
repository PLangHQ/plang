namespace app.type.item.image.rule;

/// <summary>An image is made of its own bytes, or of a text's read as base64 or a data url. A text is never a file's name
/// here: whoever sent it would have the app's own file.</summary>
internal sealed class format : text.rule.format
{
    internal override item.@this? From(item.@this sent, global::app.type.@this type, global::app.type.schema.make.@this make)
    {
        if (sent is image.@this or base64.@this or binary.@this) return sent;
        if (sent is not text.@this { RawText: { } characters }) return null;
        try { return base64.@this.Parse(characters, make.Context.App.type.list["base64"], make.Context); }
        catch (System.FormatException) { return null; }
    }
}
