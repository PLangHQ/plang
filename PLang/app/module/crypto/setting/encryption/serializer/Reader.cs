namespace app.module.crypto.setting.encryption.serializer;

/// <summary>
/// Reads what a step says of its encryption, or a saved row of it, from its record. One a step wrote variables in
/// (<c>{"password": %pw%}</c>) is read as the record it is: its value reads the variables, and the option makes the setting
/// of what they hold, never of their letters.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var type = reader.Context.App.type.list[typeof(@this)];
        if (reader.Peek() != global::app.type.format.TokenKind.Object) return new global::app.type.reader.Record(type.Name).Read(ref reader, kind);
        var record = new global::app.type.item.dict.serializer.Reader().Read(ref reader, null);
        if (record.HasVariable) return record;

        var data = new global::app.data.@this("", context: reader.Context);
        return type.Make(record, data) ?? throw new global::app.error.DeclinedException(data.Error!);
    }
}
