namespace app.type.item.wire;

/// <summary>
/// A still-encoded slice holding one written text: a string token as its document wrote it. Decoded, it is born as
/// its type by whoever asks; in formal, a step's form as written, it is the text written, never a value born in the
/// writer's context. Read, relayed and lowered as any wire is.
/// </summary>
public sealed class text : @this
{
    // made by who knows the slice is a string token: a type's read of a slot (type.Read), the reader of a variable for a
    // name it leaves unread, and a text declared anew
    internal text(string slice, global::app.type.@this type, kind.plang.@this reader, global::app.View view, bool built = false)
        : base(slice, type, reader, view, built: built) { }

    /// <summary>The text as written: the characters its string token holds, unquoted, as a source's are.</summary>
    public override string? RawText => System.Text.Json.JsonSerializer.Deserialize<string>((string)Raw);

    // its kind parses the characters, not the token they were written as
    internal override global::app.type.item.@this? Parse(global::app.actor.context.@this context)
        => (Type.kind.IsEmpty ? null : context.App.type.list.Kind(Type, context)?.Parse(RawText!, context)) is { } value
            ? Type.IsShaped ? value.Retype(Type) : value : null;

    // in formal a step's own text (the build's bytes) is the text written, unless the one writing it out opened it; any
    // other text is the value it stands for, which writes itself (a secret from plang's store is never its characters)
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.goal.step.action.formal.Writer writer)
    {
        if (Pending(writer.Context) is { } value) await value.Output(writer);
        else if (IsBuilt)
            await new global::app.type.item.text.@this(RawText!, writer.Context.App.type.list[typeof(global::app.type.item.text.@this)]).Output(writer);
        else await Write((global::app.type.format.IWriter)writer);
    }

    // re-declared, it is still one written text, read as its new type (a template is never declared over one: a
    // marked string takes the content door when it is read, and a re-declaration as a template asks for variables,
    // which a text slice never holds)
    internal override global::app.type.item.source Declared(global::app.type.@this type)
        => new text((string)Raw, type, _kind, _view, IsBuilt);
}
