namespace PLang.Tests.App.Types;

/// <summary>Every app is made from something, and its lists are a layer over what it is made from: an app made from
/// the code holds what it loads in its own layer, as a sub app does — a kind it adds to a type of the code's, or an
/// action to a module of the code's, in its own layer of that type or module; the code's own are never written.</summary>
public class OriginTests
{
    /// <summary>A kind a test adds to a type: born holding the type it is a kind of.</summary>
    private sealed class ProbeKind(global::app.type.@this owner) : global::app.type.kind.@this("webpo", owner);

    // a class to register as an action — the registry reads its attribute and interfaces only
    private sealed class Probe;

    [Test]
    public async Task AnAppMadeFromTheCode_HoldsWhatItLoads_InItsOwnLayer()
    {
        await using var app = global::PLang.Tests.Root.App("/root").Testing();
        await Assert.That(app.type.list.HasOwn).IsFalse().Because("an app is born with an empty layer over its code");

        var added = app.type.list.Add(typeof(SharedTypeListTests.SharedProbe), app.actor.list.System.Context);

        await added.IsSuccess();
        await Assert.That(app.type.list.HasOwn).IsTrue();
    }

    [Test]
    public async Task AnAppMadeFromTheCode_AddsAKind_InItsOwnLayerOfTheType()
    {
        await using var app = global::PLang.Tests.Root.App("/root").Testing();
        var image = app.type.list["image"];

        app.type.list.Add([new ProbeKind(app.type.list.Own("image"))]);

        await Assert.That(app.type.list["image"].kind["webpo"]).IsNotNull();
        await Assert.That(image.kind["webpo"]).IsNull().Because("the code's type is never written");
    }

    [Test]
    public async Task AnAppMadeFromTheCode_AddsAnAction_InItsOwnLayerOfTheModule()
    {
        await using var app = global::PLang.Tests.Root.App("/root").Testing();
        var file = app.Module("file");

        app.module.Register("file", "probe", typeof(Probe));

        await Assert.That(app.Module("file")["probe"]).IsNotNull();
        await Assert.That(file["probe"]).IsNull().Because("the code's module is never written");
    }

    [Test]
    public async Task TwoAppsMadeFromTheCode_ShareNothingTheyLoad()
    {
        await using var one = global::PLang.Tests.Root.App("/one").Testing();
        await using var two = global::PLang.Tests.Root.App("/two").Testing();

        one.type.list.Add([new ProbeKind(one.type.list.Own("image"))]);

        await Assert.That(two.type.list["image"]).IsNotSameReferenceAs(one.type.list["image"]).Because("each app's code is its own");
        await Assert.That(two.type.list["image"].kind["webpo"]).IsNull();
    }
}
