namespace app.data.schema;

using Data = global::app.data.@this;

/// <summary>
/// Reads one <c>@schema</c> layer of a Data wire object into a Data — the Data-level mirror
/// of <see cref="app.type.reader.ITypeReader"/> (which reads a value). The writer always
/// emits <c>@schema</c> first; the registry (<see cref="@this"/>) dispatches on it: <c>data</c>
/// reads the <c>{name, type, value, properties}</c> envelope, <c>signature</c> verifies the
/// attestation layer and peels to the inner data.
///
/// <para>What the read is about — its view (the signature layer gates verify on it), its asker, the source it reads —
/// is the reader's own, as for <see cref="app.type.reader.ITypeReader"/>.</para>
/// </summary>
public interface ISchemaReader
{
    /// <summary>The <c>@schema</c> value this reader handles — the registry key (mirror of
    /// <see cref="app.type.reader.ITypeReader.Kind"/>).</summary>
    string Schema { get; }

    Data Read(ref global::app.type.item.kind.json.Reader reader);
}
