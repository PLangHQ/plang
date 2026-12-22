namespace PLang.Tests.App;

/// <summary>
/// What a program adds to a thing is its <c>property</c>: each thing that keeps one (the app, an actor, a call, a goal, a
/// step, a module) answers it by name (<c>%!x.property["y"]%</c>), lists it (<c>%!x.property.list%</c>), and still
/// falls through to it with a dot (<c>%!x.y%</c>). A name read ignoring case answers at its first read, so each keeper's
/// node is read here.
/// </summary>
public class PropertyTests
{
    private static global::app.type.item.variable.@this Variable(string path, global::app.type.list.@this types)
        => new global::app.type.item.variable.parser.@this(path, types).Variable.Single();

    private static async Task<global::app.data.@this> Set(global::app.actor.context.@this ctx, string path, object? value)
        => await Variable(path, ctx.App.type.list).Set(ctx.Ok(value), ctx);

    private static async Task<global::app.data.@this> Read(global::app.actor.context.@this ctx, string path)
        => await Variable(path, ctx.App.type.list).Start(ctx);

    // The keeper held as %k%, given the property `home`, answers it every way a program reads it.
    private static async Task Keeps(global::app.actor.context.@this ctx, global::app.type.item.@this keeper)
    {
        await ctx.Variable.Set("k", new global::app.data.@this("k", keeper, context: ctx));
        await (await Set(ctx, "%k.home%", ctx.Text("lights"))).IsSuccess();

        await Assert.That((await (await Read(ctx, "%k.home%")).Value())?.ToString()).IsEqualTo("lights");
        await Assert.That((await (await Read(ctx, "%k.property[\"home\"]%")).Value())?.ToString()).IsEqualTo("lights");
        var list = await Read(ctx, "%k.property.list%");
        await list.IsSuccess();
        var added = (await list.Value<global::app.type.item.list.@this>())!.Items(ctx).Select(each => each.Peek()?.ToString()).ToList();
        await Assert.That(added).IsEquivalentTo(new[] { "lights" });
    }

    [Test]
    public async Task TheApp_AnswersItsProperty()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        await Keeps(app.actor.list.User.Context, app);
    }

    [Test]
    public async Task AnActor_AnswersItsProperty()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        await Keeps(app.actor.list.User.Context, app.actor.list.User);
    }

    [Test]
    public async Task ACall_AnswersItsProperty()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var ctx = app.actor.list.User.Context;
        await using var frame = ctx.call.Push(names: null, await ctx.call.Setting());
        await Keeps(ctx, frame);
    }

    [Test]
    public async Task AGoal_AnswersItsProperty()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var ctx = app.actor.list.User.Context;
        await Keeps(ctx, Make.Goal(ctx, "Start", Make.Step("a step")));
    }

    [Test]
    public async Task AStep_AnswersItsProperty()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var ctx = app.actor.list.User.Context;
        await Keeps(ctx, Make.Goal(ctx, "Start", Make.Step("a step")).Step[0]);
    }

    // A root of the module tests' own, its test session open (its store in memory): what one test adds to its modules
    // never reads through into another's.
    private static global::app.@this Maker()
    {
        var maker = global::PLang.Tests.Root.App("/");
        maker.Test().list.Open(maker.actor.list.User);
        return maker;
    }

    [Test]
    public async Task AModule_AnswersItsProperty()
    {
        await using var root = Maker();
        await using var app = root.actor.list.User.Sub("/app").Testing();
        var ctx = app.actor.list.User.Context;
        // the app's own module of that name: a write through its modules makes it
        await (await Set(ctx, "%!app.module[\"file\"].home%", ctx.Text("lights"))).IsSuccess();
        await Keeps(ctx, app.module.Named("file")!);
    }

    // A module of the app this one was made from, held in a variable, refuses a property this app adds; in its own app
    // it takes it.
    [Test]
    public async Task AModuleHeldInAVariable_IsRefusedFromTheSubApp_AndTakenInItsOwnApp()
    {
        await using var root = Maker();
        await using var app = root.actor.list.User.Sub("/app").Testing();
        var ctx = app.actor.list.User.Context;
        var maker = root.module.Named("file")!;
        await ctx.Variable.Set("k", new global::app.data.@this("k", maker, context: ctx));

        var refused = await Set(ctx, "%k.awning%", ctx.Text("striped"));

        await Assert.That(refused.Error?.Key).IsEqualTo("ModuleShared");
        await Assert.That(maker.property["awning"]).IsNull();

        var own = root.actor.list.User.Context;
        await own.Variable.Set("k", new global::app.data.@this("k", maker, context: own));
        await (await Set(own, "%k.awning%", own.Text("striped"))).IsSuccess();
        await Assert.That(maker.property["awning"]?.Peek()?.ToString()).IsEqualTo("striped");
    }

    // A sub app's layer of a module reads its maker's properties through: one the maker adds after the layer exists is
    // seen by the sub app.
    [Test]
    public async Task AModulesLayer_SeesAPropertyItsMakerAddsLater()
    {
        await using var root = Maker();
        await using var app = root.actor.list.User.Sub("/app").Testing();
        var ctx = app.actor.list.User.Context;
        await (await Set(ctx, "%!app.module[\"file\"].mine%", ctx.Text("here"))).IsSuccess();
        var own = root.actor.list.User.Context;
        await own.Variable.Set("k", new global::app.data.@this("k", root.module.Named("file")!, context: own));

        await (await Set(own, "%k.bell%", own.Text("rings"))).IsSuccess();

        await Assert.That((await (await Read(ctx, "%!app.module[\"file\"].bell%")).Value())?.ToString()).IsEqualTo("rings");
        await Assert.That((await (await Read(ctx, "%!app.module[\"file\"].mine%")).Value())?.ToString()).IsEqualTo("here");
    }

    // A sub app's layer of a module reads through to the module its maker answers now: a property the maker writes through
    // its own modules (which makes the maker's own layer) after the sub app's layer exists is the sub app's to read.
    [Test]
    public async Task AModulesLayer_SeesItsMakersLaterLayer()
    {
        await using var root = Maker();
        await using var app = root.actor.list.User.Sub("/app").Testing();
        var ctx = app.actor.list.User.Context;
        await (await Set(ctx, "%!app.module[\"file\"].mine%", ctx.Text("here"))).IsSuccess();
        var own = root.actor.list.User.Context;

        await (await Set(own, "%!app.module[\"file\"].x%", own.Text("seen"))).IsSuccess();

        await Assert.That((await (await Read(ctx, "%!app.module[\"file\"].x%")).Value())?.ToString()).IsEqualTo("seen");
    }

    // A sub app's module is its own layer over its maker's: a property written through the app's modules lands in that
    // layer, and the maker's module never sees it.
    [Test]
    public async Task AModulesProperty_WrittenInASubApp_IsTheSubAppsAlone()
    {
        await using var root = Maker();
        await using var app = root.actor.list.User.Sub("/app").Testing();
        var ctx = app.actor.list.User.Context;
        var maker = root.module.Named("file")!;

        await (await Set(ctx, "%!app.module[\"file\"].porch%", ctx.Text("lights"))).IsSuccess();

        await Assert.That((await (await Read(ctx, "%!app.module[\"file\"].porch%")).Value())?.ToString()).IsEqualTo("lights");
        await Assert.That(maker.property["porch"]).IsNull();
        await Assert.That(app.module.Named("file")).IsNotSameReferenceAs(maker);
    }

    // A variable's own value keeps what is added to it on its binding; on the wire that rides as the record's `property`.
    [Test]
    public async Task AValuesAddedProperty_RidesTheWire_AsProperty()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var ctx = app.actor.list.User.Context;
        await ctx.Variable.Set("name", new global::app.data.@this("name", "Ingi", context: ctx));
        await (await Set(ctx, "%name.lang%", ctx.Text("is"))).IsSuccess();
        var plang = app.type.list.Format("plang")!;

        using var wire = new MemoryStream();
        await (await plang.Encode(wire, await ctx.Variable.Get("name"), ctx)).IsSuccess();
        var written = System.Text.Encoding.UTF8.GetString(wire.ToArray());
        await Assert.That(written).Contains("\"property\"");
        await Assert.That(written).DoesNotContain("\"kept\"");

        var back = await plang.Decode(wire.ToArray(), ctx, "name");
        await back.IsSuccess();
        await ctx.Variable.Set("again", back);
        await Assert.That((await (await Read(ctx, "%again.lang%")).Value())?.ToString()).IsEqualTo("is");
    }

    // An actor's property is the run's state: a snapshot's text keeps it, and a fresh app's actor has it back.
    [Test]
    public async Task AnActorsProperty_ComesBackThroughASnapshotsText()
    {
        await using var src = global::PLang.Tests.Parent.App("/src").Testing();
        var context = src.actor.list.User.Context;
        await context.Variable.Set("k", new global::app.data.@this("k", src.actor.list.User, context: context));
        await (await Set(context, "%k.home%", context.Text("lights"))).IsSuccess();
        var text = await src.Snapshot(context).Saved().Text(context);

        await using var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var into = dst.actor.list.User.Context;
        await dst.Restore(await into.Snapshot(text), into);

        await into.Variable.Set("k", new global::app.data.@this("k", dst.actor.list.User, context: into));
        await Assert.That((await (await Read(into, "%k.home%")).Value())?.ToString()).IsEqualTo("lights");
    }
}
