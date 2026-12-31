using app;

namespace app.data;

/// <summary>
/// Data writes ITSELF to the wire — each type emits its own form via
/// <see cref="@this.Output"/> / <c>item.Output</c>. One async pass, resolving
/// lazily at each node — no pre-resolve walk, no Normalize tree.
///
/// <para>Bounded: the view that uses a value (Out) caps how deep values that name each other go, so a reference cycle
/// raises a typed error at serialize-time — no silent truncation.</para>
/// </summary>
public partial class @this
{
    /// <summary>
    /// Data writes ITSELF to the wire — it owns its <c>@schema</c> layer (its identity), then its
    /// <c>type</c>, then the underlying <c>value</c> (delegated to the item), then <c>properties</c>, in the
    /// views that show them.
    /// One async pass, resolving lazily at each node — no pre-resolve walk, no Normalize tree.
    /// <paramref name="layer"/>: this Data begins a layer of plang's own format.
    /// </summary>
    public System.Threading.Tasks.ValueTask Output(global::app.type.format.IWriter writer, bool layer = false)
        // The view writes it: its record around what it holds (its value, or — when it failed — its error); one whose value
        // holds variables kept as written (Store), used (Out), or both (Debug). What crosses writes the record of the
        // Data the value resolves to — its type, not the template's.
        // One that is closed is no record: where it is written whole, its value is the layer. What the view shows beside it
        // has no place in that layer, nor has who signed it where plang keeps it, so with any it is a value in a record as
        // any other.
        => layer && IsClosed && writer.View.Properties(this) == null && !HasProperty
           && (_signature == null || !ReferenceEquals(writer.View, View.Store)) ? _item.Output(writer) : writer.View.Write(this, writer, layer);
}
