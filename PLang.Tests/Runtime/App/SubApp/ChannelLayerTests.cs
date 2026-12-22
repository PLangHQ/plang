namespace PLang.Tests.App.SubApp;

/// <summary>A sub app's actors take their maker's channels: their channel list is born over the maker actor's, a name it
/// holds none of is the maker's, and what it registers stays its own. A sub app wires no console of its own, so the app
/// started under the terminal's owner writes and reads through it.</summary>
public class ChannelLayerTests
{
    private static global::app.@this Root() => global::PLang.Tests.Root.App("/maker", global::app.Wiring.none).Testing();

    [Test]
    public async Task ASubAppsActor_ReadsANameItHoldsNoneOf_ThroughItsMaker()
    {
        await using var maker = Root();
        var channels = maker.actor.list.User.Channel;
        var probe = global::app.channel.type.stream.@this.Memory(channels, "probe", global::app.channel.ChannelDirection.Output);
        channels.Register(probe);

        await using var sub = maker.actor.list.User.Sub("/maker/sub").Testing();

        await Assert.That(sub.actor.list.User.Channel.Get("probe")).IsSameReferenceAs(probe);
        await Assert.That(sub.actor.list.System.Channel.Get("probe")).IsSameReferenceAs(probe);
        await Assert.That(sub.actor.list.User.Channel.Contains("probe")).IsTrue();
        await Assert.That(sub.actor.list.User.Channel.list.Count(c => c.Name == "probe")).IsEqualTo(1);
    }

    [Test]
    public async Task WhatASubAppRegisters_StaysItsOwn()
    {
        await using var maker = Root();
        var channels = maker.actor.list.User.Channel;
        channels.Register(global::app.channel.type.stream.@this.Memory(channels, "probe", global::app.channel.ChannelDirection.Output));
        await using var sub = maker.actor.list.User.Sub("/maker/sub").Testing();
        var own = sub.actor.list.User.Channel;

        var mine = global::app.channel.type.stream.@this.Memory(own, "probe", global::app.channel.ChannelDirection.Output);
        own.Register(mine);

        await Assert.That(own.Get("probe")).IsSameReferenceAs(mine).Because("its own shadows its maker's by the name");
        await Assert.That(channels.Get("probe")).IsNotSameReferenceAs(mine).Because("the maker's list is never written");
        await Assert.That(own.list.Count(c => c.Name == "probe")).IsEqualTo(1);
    }

    [Test]
    public async Task ASubApp_WiresNoConsoleOfItsOwn()
    {
        await using var maker = Root();
        await using var sub = maker.actor.list.User.Sub("/maker/sub").Testing();

        await Assert.That(sub.actor.list.User.Channel.Get(global::app.channel.list.@this.Output)).IsNull()
            .Because("its maker, wired with none, has no output, and the sub app makes none of its own");
        global::app.@this.WireConsoleChannels(maker.actor.list.User, interactiveInput: true);
        await Assert.That(sub.actor.list.User.Channel.Get(global::app.channel.list.@this.Output))
            .IsSameReferenceAs(maker.actor.list.User.Channel.Get(global::app.channel.list.@this.Output));
    }
}
