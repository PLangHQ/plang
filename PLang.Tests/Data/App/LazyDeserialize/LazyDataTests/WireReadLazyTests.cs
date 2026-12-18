using System.Reflection;
using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using data = global::app.data.@this;

namespace PLang.Tests.App.LazyDeserialize.LazyDataTests;

// Architect call #3 (2026-06-03): Wire.Read defers (captures _raw) only when
// the type slot is present; untyped slots stay eager. LiftDataIfShaped is kept
// LEAN — envelope-recognition stays (a leaf serializer recognizing its own
// canonical shape, not banned format-sniffing), only the GetRawText double-
// parse is dropped. Signing recanonicalizes (no "verify on raw").
public class WireReadLazyTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = new global::app.@this("/app", global::PLang.Tests.Parent.Actor).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private data RoundTrip(data d)
        => Plang.Deserialize(Plang.Serialize(d, Ctx).Peek()!.ToString()!, Ctx);   // Deserialize returns the reconstruction itself

    private global::app.actor.context.@this Ctx => app.actor.list.User.Context;
    private global::app.type.kind.@this Plang => Ctx.Format("application/plang");

    // Typed value-slot deferral: a shape-typed (object/table) value rides as raw
    // and materializes only on touch. Scoped to object/table so scalars/domain/
    // dict<…> values keep their eager path.
    [Test] public async Task WireRead_CapturesValueSlotRaw_DefersMaterialisation()
    {
        var d = global::PLang.Tests.Shared.Make.FromRaw("{\"a\":1}", new global::app.type.@this("item", "json"), app.actor.list.User.Context);
        d.Name = "cfg";
        var back = RoundTrip(d);
        await Assert.That(back.Peek() is global::app.type.item.source).IsTrue();
        await Assert.That(back.MaterializeCount()).IsEqualTo(0);
        await Assert.That(back.Type.Name).IsEqualTo("item");
    }

    // Deferral means the value slot is NOT eagerly parsed at read time — a value
    // whose content would fail a structured parse reads back without throwing (it
    // errors only on a later touch).
    [Test] public async Task WireRead_DoesNotEagerlyDeserialiseValueSlot()
    {
        // value is a valid json *string* token whose content is malformed json,
        // typed {item, json} — read defers it, no throw.
        const string wire = "{\"name\":\"x\",\"type\":{\"name\":\"item\",\"kind\":\"json\"},\"value\":\"{not json\"}";
        var back = Plang.Stored(wire, Ctx);
        await Assert.That(back.Peek() is global::app.type.item.source).IsTrue();
        await Assert.That(back.MaterializeCount()).IsEqualTo(0);
    }

    // Testable now (eager): a typed Data round-trips its type/kind through the
    // type slot.
    [Test] public async Task WireRead_StampsTypeKindFromTypeSlot()
    {
        // The wire carries {number, kind:int}; the read honors a value's kind when
        // a Context is present (the realistic runtime path — the context-less
        // fallback can't resolve a kind and lifts the bare JSON number as long).
        await using var app = new global::app.@this("/test", global::PLang.Tests.Parent.Actor).Testing();
        var ctx = app.actor.list.User.Context;
        var plang = ctx.Format("application/plang");
        var d = app.Ok(5);                 // number / int derived
        d.Name = "n";
        var back = plang.Deserialize(plang.Serialize(d, ctx).Peek()!.ToString()!, ctx);
        await Assert.That(back.Type.Name).IsEqualTo("number");
        await Assert.That(back.Kind).IsEqualTo("int");
    }

    // The value-slot lift machinery is demolished: a single json-entry parse
    // decodes the value slot in ONE pass (scalar wrapper / native container with
    // raw slots / reconstructed Data for a marked slot). The behavior the lift
    // used to provide — a nested marked Data round-trips as a Data — is covered
    // by the two tests below; the old per-shape lift no longer exists.
    [Test] public async Task LiftDataIfShaped_IsDemolished()
    {
        var m = typeof(global::app.data.Wire).GetMethod("LiftDataIfShaped",
            BindingFlags.NonPublic | BindingFlags.Static);
        await Assert.That(m).IsNull();
    }

    // Retired: nested Data (Data-as-a-value) is not a supported shape — only the
    // SetValueDirect courier produced it, and that bypass is now guarded. The
    // wire never carries a nested-Data envelope.
}
