namespace PLang.Tests.App.Core;

/// <summary>An app made by an actor: its System is born from that actor — it stops when the caller stops — but it is
/// its own actor, with its own memory, channels and settings, and, in a folder of its own, its own identity.</summary>
public class ChildSystemTests
{
    private global::app.@this _parent = null!;
    private global::app.@this _child = null!;
    private global::app.actor.@this Caller => _parent.actor.list.User;
    private global::app.actor.@this System => _child.actor.list.System;

    [Before(Test)]
    public void Setup()
    {
        // the real identity code (its keys stubbed): each app's identity comes from its own store
        _parent = new global::app.@this("/parent", global::PLang.Tests.Parent.Actor).Testing().TestSigning();
        _child = new global::app.@this("/parent/child", Caller).Testing();
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _child.DisposeAsync();
        await _parent.DisposeAsync();
    }

    [Test]
    public async Task AChildInItsOwnFolder_HasItsOwnIdentity_NotItsCallers()
    {
        // each %MyIdentity% loaded in its own app, from the store of the folder it sits on
        var callers = (global::app.module.identity.Identity)(await (await Caller.Context.Variable.Get("MyIdentity")).Held())!;
        var childs = (global::app.module.identity.Identity)(await (await System.Context.Variable.Get("MyIdentity")).Held())!;
        await Assert.That(await callers.Load(Caller.Context)).IsNull();
        await Assert.That(await childs.Load(System.Context)).IsNull();
        await Assert.That(childs.PublicKey).IsNotEqualTo(callers.PublicKey);
    }

    [Test]
    public async Task AChildsSystem_StopsWithItsCaller()
    {
        await Assert.That(System.CancellationToken.IsCancellationRequested).IsFalse();

        Caller.Cancel();

        await Assert.That(System.CancellationToken.IsCancellationRequested).IsTrue();
        await Assert.That(_child.actor.list.User.CancellationToken.IsCancellationRequested).IsTrue();
    }

    [Test]
    public async Task AChildsSystem_KeepsItsOwnMemoryChannelsAndSettings()
    {
        await System.Context.Variable.Set("seen", "the child's");
        System.Channel.Register(new global::app.channel.type.console.@this(System.Channel, "child-only",global::System.IO.Stream.Null,
            global::app.channel.ChannelDirection.Output));
        var address = System.Setting.Address(typeof(global::app.setting.@this), "environment");
        await System.Setting.Set(address, new global::app.type.item.text.@this("child", _child.type.list[typeof(global::app.type.item.text.@this)])).IsSuccess();

        await Assert.That(System).IsNotSameReferenceAs(Caller);
        await Assert.That(await Caller.Context.Variable.GetValue("seen")).IsNull();
        await Assert.That(Caller.Channel.Contains("child-only")).IsFalse();
        await Assert.That((await (await Caller.Setting.Get(address)).Value())?.ToString()).IsNotEqualTo("child");
    }
}
