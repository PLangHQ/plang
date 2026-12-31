namespace app.module.crypto.setting.encryption.serializer;

/// <summary>
/// Reads what a step says of its encryption, or a saved row of it, as the record it is written as
/// (<c>{"password": %pw%}</c>): the option makes the setting of it at the run, when its variables are read. So whoever asks
/// what the step wrote finds all of it, a password too, which the setting itself shows nobody.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        if (reader.Peek() == global::app.type.format.TokenKind.Object)
            return new global::app.type.item.dict.serializer.Reader().Read(ref reader, null);
        return new global::app.type.reader.Record(reader.Context.App.type.list[typeof(@this)].Name).Read(ref reader, kind);
    }
}
