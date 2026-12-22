namespace PLang.Tests.App.SubApp;

/// <summary>An app holds what it adds to a type or a module it shares in a layer of its own: the first kind it adds to
/// `text` makes its own `text` over the shared one, the first action it adds to `variable` its own `variable`. Its
/// lookups find its layer first, the shared ones are never written, and an app that adds nothing makes no layer.</summary>
public class LayerTests
{
    /// <summary>A kind a test adds to text: born holding the type it is a kind of, answering to a MIME.</summary>
    private sealed class ProbeKind(global::app.type.@this owner, string name = "webpx", string mime = "image/webpx")
        : global::app.type.kind.@this(new global::app.Attributes.FormatAttribute(name, mime, "." + name), owner);

    // a class to register as an action — the registry reads its attribute and interfaces only
    private sealed class Probe;

    private static global::app.@this Root() => global::PLang.Tests.Root.App("/maker").Testing();

    private static global::app.@this Sub(global::app.@this maker, string name)
        => maker.actor.list.User.Sub("/maker/" + name).Testing();

    // what a plugin brings: a kind on text and an action in variable
    private static void Load(global::app.@this app)
    {
        app.type.list.Add([new ProbeKind(app.type.list.Own("text"))]);
        app.module.Register("variable", "probe", typeof(Probe));
    }

    [Test]
    public async Task ASubApp_UsesWhatItAdds_ItsMakerFindsNeither()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");
        var text = maker.type.list["text"];
        var kinds = text.kind.Keys.Count();
        var variable = maker.module.Named("variable")!;
        var actions = variable.Count;

        Load(sub);

        await Assert.That(sub.type.list["text"].kind["webpx"]).IsNotNull();
        await Assert.That(sub.type.list.Mime("image/webpx").Owner?.Name).IsEqualTo("text");
        await Assert.That(sub.type.list["text"].kind["md"]).IsNotNull().Because("a layer reads the shared type's kinds through");
        await Assert.That(sub.module.Named("variable")!["probe"]).IsNotNull();
        await Assert.That(sub.module.Named("variable")!["set"]).IsNotNull().Because("a layer reads the shared module's actions through");
        await Assert.That(sub.module.list.Items().Count(m => m.Name == "variable")).IsEqualTo(1).Because("a layer is a name, not a row");
        await Assert.That(sub.module.Modules.Single(m => m.Name == "variable")).IsSameReferenceAs(sub.module.Named("variable"));
        await Assert.That((await (await sub.module.Get("variable", sub.actor.list.System.Context)).Value())!["probe"]).IsNotNull();

        await Assert.That(maker.type.list["text"]).IsSameReferenceAs(text);
        await Assert.That(text.kind["webpx"]).IsNull().Because("the shared type is never written");
        await Assert.That(text.kind.Keys.Count()).IsEqualTo(kinds);
        await Assert.That(maker.type.list.HasKind("webpx")).IsFalse();
        await Assert.That(maker.module.Named("variable")).IsSameReferenceAs(variable);
        await Assert.That(variable["probe"]).IsNull().Because("the shared module is never written");
        await Assert.That(variable.Count).IsEqualTo(actions);
    }

    // A sub app's layer reads through to what its maker answers at each read: a kind the maker adds to text, and an action
    // it adds to variable, after the sub app made its own layers of both, are the sub app's too — and the action runs.
    [Test]
    public async Task ASubAppsLayers_SeeWhatItsMakerAddsLater()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");
        sub.type.list.Add([new ProbeKind(sub.type.list.Own("text"), "subk", "image/subk")]);
        sub.module.Register("variable", "subprobe", typeof(Probe));

        maker.type.list.Add([new ProbeKind(maker.type.list.Own("text"))]);
        maker.module.Register("variable", "again", typeof(global::app.module.variable.Set));

        await Assert.That(sub.type.list["text"].kind["subk"]).IsNotNull();
        await Assert.That(sub.type.list["text"].kind["webpx"]).IsNotNull().Because("the maker's later layer of text is read through");
        await Assert.That(sub.module.Named("variable")!["subprobe"]).IsNotNull();
        await Assert.That(sub.module.Named("variable")!["again"]).IsNotNull().Because("the maker's later layer of variable is read through");
        var context = sub.actor.list.User.Context;
        await (await (await context.Action("variable.again(Name=%y%, Value=7)")).Start(context)).IsSuccess();
        await Assert.That((await (await context.Variable.Get("y")).Value())?.ToString()).IsEqualTo("7");
    }

    // what a program reads when it lists the app's types or modules (%!app.type.list%, %!app.module.list%)
    private static async Task<List<object?>> Listed(global::app.type.item.list.@this list, global::app.@this app)
    {
        var listed = new List<object?>();
        foreach (var row in list.Items(app.actor.list.System.Context)) listed.Add(await row.Value());
        return listed;
    }

    [Test]
    public async Task ASubAppsLists_ShowItsLayers_ItsMakersTheShared()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");
        Load(sub);

        var types = (await Listed(sub.type.list, sub)).OfType<global::app.type.@this>().Where(t => t.Name == "text").ToList();
        await Assert.That(types.Count).IsEqualTo(1);
        await Assert.That(types[0].kind["webpx"]).IsNotNull();
        var modules = (await Listed(sub.module.list, sub)).OfType<global::app.module.@this>().Where(m => m.Name == "variable").ToList();
        await Assert.That(modules.Count).IsEqualTo(1);
        await Assert.That(modules[0]["probe"]).IsNotNull();

        var shared = (await Listed(maker.type.list, maker)).OfType<global::app.type.@this>().Single(t => t.Name == "text");
        await Assert.That(shared.kind["webpx"]).IsNull();
        var module = (await Listed(maker.module.list, maker)).OfType<global::app.module.@this>().Single(m => m.Name == "variable");
        await Assert.That(module["probe"]).IsNull();
    }

    [Test]
    public async Task ASubAppsLists_AtAnIndex_AnswerTheRowTheyShow()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");
        Load(sub);
        var context = sub.actor.list.System.Context;

        var text = (await Listed(sub.type.list, sub)).FindIndex(t => t is global::app.type.@this { Name: "text" });
        var type = (global::app.type.@this?)await sub.type.list.At(text, context)!.Value();
        await Assert.That(type!.kind["webpx"]).IsNotNull();
        var variable = (await Listed(sub.module.list, sub)).FindIndex(m => m is global::app.module.@this { Name: "variable" });
        var module = (global::app.module.@this?)await sub.module.list.At(variable, context)!.Value();
        await Assert.That(module!["probe"]).IsNotNull();
    }

    [Test]
    public async Task ALayeredType_IsWalkedOnce()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");

        Load(sub);

        // a walk of the types meets text once, its layer, and finds a kind of it with no clash between the two
        await Assert.That(sub.type.list.HasKind("webpx")).IsTrue();
        await Assert.That(sub.type.list.Format("md")?.Owner?.Name).IsEqualTo("text");
        await Assert.That(sub.type.list.Mime("text/plain").Owner?.Name).IsEqualTo("text");
    }

    [Test]
    public async Task ASiblingMadeAfter_SeesNeither()
    {
        await using var maker = Root();
        await using var first = Sub(maker, "first");
        Load(first);

        await using var sibling = Sub(maker, "sibling");

        await Assert.That(sibling.type.list["text"].kind["webpx"]).IsNull();
        await Assert.That(sibling.type.list.HasKind("webpx")).IsFalse();
        await Assert.That(sibling.module.Named("variable")!["probe"]).IsNull();
    }

    [Test]
    public async Task AChildMadeAfterItsMakerLoaded_SeesBoth()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");
        Load(sub);

        await using var child = sub.actor.list.User.Sub("/maker/sub/child").Testing();

        await Assert.That(child.type.list["text"].kind["webpx"]).IsNotNull();
        await Assert.That(child.type.list["text"]).IsSameReferenceAs(sub.type.list["text"]).Because("read through its maker's layer");
        await Assert.That(child.module.Named("variable")!["probe"]).IsNotNull();
        await Assert.That(child.module.Named("variable")).IsSameReferenceAs(sub.module.Named("variable"));
    }

    [Test]
    public async Task TheRoot_HoldsWhatItAdds_InItsOwnLayer()
    {
        await using var root = Root();
        var text = root.type.list["text"];
        var variable = root.module.Named("variable")!;

        Load(root);

        await Assert.That(root.type.list["text"]).IsNotSameReferenceAs(text).Because("the root's text is a layer over the code's");
        await Assert.That(root.type.list["text"].kind["webpx"]).IsNotNull();
        await Assert.That(text.kind["webpx"]).IsNull();
        await Assert.That(root.module.Named("variable")).IsNotSameReferenceAs(variable);
        await Assert.That(variable["probe"]).IsNull();
    }

    [Test]
    public async Task ASubAppThatAddsNothing_MakesNoLayer()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");
        _ = sub.type.list["text"].kind["md"];
        _ = sub.module.Named("variable")!["set"];

        await Assert.That(sub.type.list["text"]).IsSameReferenceAs(maker.type.list["text"]);
        await Assert.That(sub.module.Named("variable")).IsSameReferenceAs(maker.module.Named("variable"));
        await Assert.That(sub.module.list.Items().Count(m => m.Name == "variable")).IsEqualTo(1);
    }

    [Test]
    public async Task ASubAppsBirth_MakesNoLayer()
    {
        await using var maker = Root();
        for (var i = 0; i < 5; i++) { await using var warm = Sub(maker, "w" + i); }

        var from = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20; i++) { await using var sub = Sub(maker, "b" + i); }
        var born = (System.GC.GetAllocatedBytesForCurrentThread() - from) / 20;

        // 55,410 bytes on this machine; 61,628 with a layer of text and of variable made at birth
        await Assert.That(born).IsLessThan(58_500L).Because("a layer is made by the first kind or action an app adds");
    }

    [Test]
    public async Task AKindBornOnATypeBelow_IsRefused()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");
        var text = sub.type.list["text"];

        await Assert.That(() => sub.type.list.Add([new ProbeKind(text)])).Throws<System.InvalidOperationException>();
        await Assert.That(text.kind["webpx"]).IsNull();
    }

    [Test]
    public async Task AKindOfAShadowedName_ReplacesIt_InTheLayer()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");
        var md = maker.type.list["text"].kind["md"]!;

        // the same name and MIME as the shared md: the layer's replaces it here, no clash with the one below
        sub.type.list.Add([new ProbeKind(sub.type.list.Own("text"), "md", md.Mime[0])]);

        await Assert.That(sub.type.list["text"].kind["md"]).IsNotSameReferenceAs(md);
        await Assert.That(sub.type.list.Mime(md.Mime[0])).IsSameReferenceAs(sub.type.list["text"].kind["md"]);
        await Assert.That(maker.type.list["text"].kind["md"]).IsSameReferenceAs(md);
    }

    [Test]
    public async Task RemovingALayerModule_RemovesOnlyTheLayer()
    {
        await using var maker = Root();
        await using var sub = Sub(maker, "sub");
        Load(sub);
        var layer = sub.module.Named("variable")!;

        var removed = await layer.Remove(sub.actor.list.System.Context);

        await removed.IsSuccess();
        await Assert.That(sub.module.Named("variable")).IsSameReferenceAs(maker.module.Named("variable"));
        await Assert.That(sub.module.Named("variable")!["probe"]).IsNull();
        await Assert.That(sub.module.Named("variable")!["set"]).IsNotNull();
    }

    // alone: the held bytes are the process's
    [Test, NotInParallel]
    public async Task ManySubApps_ThatEachLoad_HoldNothingAfter()
    {
        await using var maker = Root();
        var text = maker.type.list["text"];
        var kinds = text.kind.Keys.Count();
        var actions = maker.module.Named("variable")!.Count;

        async Task Round(int from, int count)
        {
            for (var i = from; i < from + count; i++)
            {
                await using var sub = Sub(maker, "s" + i);
                Load(sub);
            }
        }

        await Round(0, 20);
        var before = Held();
        await Round(20, 200);
        var after = Held();

        await Assert.That(text.kind.Keys.Count()).IsEqualTo(kinds);
        await Assert.That(maker.module.Named("variable")!.Count).IsEqualTo(actions);
        // 40,288 bytes on this machine (30,376 for 200 that load nothing: a one-off, 400 hold no more); 7,757,656 with
        // each of the 200 held
        await Assert.That(after - before).IsLessThan(600_000L).Because("a sub app's layers go with it");
    }

    // the held bytes after a full collection
    private static long Held()
    {
        System.GC.Collect();
        System.GC.WaitForPendingFinalizers();
        System.GC.Collect();
        return System.GC.GetTotalMemory(true);
    }
}
