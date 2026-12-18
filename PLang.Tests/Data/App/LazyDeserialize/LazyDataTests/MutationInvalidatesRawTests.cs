using System.Reflection;
using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using data = global::app.data.@this;
using type = global::app.type.@this;

namespace PLang.Tests.App.LazyDeserialize.LazyDataTests;

// `_raw` stays authoritative until a mutation; a mutation invalidates it.
// If anything cleared `_raw` on a read, verbatim passthrough + signing break.
public class MutationInvalidatesRawTests
{
    private static global::app.@this NewApp()
        => new(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-mutraw-" + System.Guid.NewGuid().ToString("N")[..8]), global::PLang.Tests.Parent.Actor);

    private static data RawBacked(global::app.actor.context.@this ctx)
        => global::PLang.Tests.Shared.Make.FromRaw("5", ctx.App.type.list[new type("number", "int"), ctx], ctx, "n");

    [Test] public async Task SetValueDirect_InvalidatesRaw()
    {
        await using var app = NewApp();
        var d = RawBacked(app.actor.list.User.Context);
        await Assert.That(d.Peek() is global::app.type.item.source).IsTrue();
        // SetValueDirect is the private mutation seam (RehydrateNestedData etc.);
        // invoke it directly to pin that it clears _raw.
        var m = typeof(data).GetMethod("SetValueDirect", BindingFlags.NonPublic | BindingFlags.Instance);
        m!.Invoke(d, new object?[] { 99 });
        await Assert.That(d.Peek() is global::app.type.item.source).IsFalse();
    }

    [Test] public async Task NavigationSet_InvalidatesRaw()
    {
        await using var app = NewApp();
        var d = RawBacked(app.actor.list.User.Context);
        await Assert.That(d.Peek() is global::app.type.item.source).IsTrue();
        // The public mutation (assigning Value) is what a navigation-set lands on.
        d.SetValue(99);
        await Assert.That(d.Peek() is global::app.type.item.source).IsFalse();
    }

    // Independent #7 — end-to-end after a mutation, serialize renders from the
    // value (renderer), not the stale raw. (Wire raw-aware emission lands with
    // Stage 4's channel sources; pinned here once Wire.Write reads _raw.)
    [Test] public async Task AfterMutation_SerializeUsesRenderer_NotRaw()
    {
        await using var app = NewApp();
        var ctx = app.actor.list.User.Context;
        var d = global::PLang.Tests.Shared.Make.FromRaw("{\"port\":8080}", ctx.App.type.list[new type("item", "json"), ctx], ctx, "cfg");
        d.SetValue("mutated");   // mutation clears _raw — raw is no longer authoritative

        var wire = (await app.actor.list.User.Context.Format("application/plang").Serialize(d, app.actor.list.User.Context).Value())!.Clr<string>()!;
        await Assert.That(wire).Contains("\"value\":\"mutated\""); // renderer output
        // not the stale raw — its key, never its number: a signature's timestamp can hold any digits
        await Assert.That(wire).DoesNotContain("\"port\"");
    }
}
