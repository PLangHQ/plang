namespace PLang.Tests.App.Modules.goal;

/// <summary>A cancel that comes as an action ends: what the action answered is kept, and nothing new starts.</summary>
public class CancelledChainTests : variable.NeverSetFixture
{
    // an output that cancels the run when it is written to, and is cut off by it when it says so
    private sealed class Cancelling : global::app.channel.@this
    {
        private readonly global::app.actor.context.@this _context;
        private readonly System.Threading.CancellationTokenSource _cancel;
        private readonly bool _cut;
        public Cancelling(global::app.actor.context.@this context, System.Threading.CancellationTokenSource cancel, bool cut) : base(context.Actor!.Channel)
        { _context = context; _cancel = cancel; _cut = cut; Name = "output"; Direction = global::app.channel.ChannelDirection.Bidirectional; }
        public override Task<global::app.data.@this> Write(global::app.data.@this data, CancellationToken ct = default)
        {
            _cancel.Cancel();
            if (_cut) _cancel.Token.ThrowIfCancellationRequested();
            return Task.FromResult(_context.Ok("written"));
        }
        public override Task<global::app.data.@this> Read(CancellationToken ct = default) => Task.FromResult(_context.Ok((object?)null));
        public override Task<global::app.data.@this> Ask(global::app.module.output.ask action, CancellationToken ct = default) => Task.FromResult(_context.Ok((object?)null));
    }

    private async Task Cancelled(bool cut)
    {
        var goal = await Goal("Start", "output.write(Data=1); variable.set(Name=%r%, Value=%!data%); variable.set(Name=%next%, Value=1)");
        using var cancel = new System.Threading.CancellationTokenSource();
        Ctx.PushCancellation(cancel);
        Ctx.Actor!.Channel.Register(new Cancelling(Ctx, cancel, cut));
        try { await goal.Step[0].Start(Ctx); }
        catch (System.OperationCanceledException) { }
        finally { Ctx.PopCancellation(); }
    }

    [Test]
    public async Task AnActionThatEnded_IsKept_AndNothingAfterItRuns()
    {
        await Cancelled(cut: false);

        await Assert.That(await IsSet("r")).IsTrue();
        await Assert.That(await Held("r")).IsEqualTo("written");
        await Assert.That(await IsSet("next")).IsFalse();
    }

    [Test]
    public async Task AnActionCutOff_KeepsNothing()
    {
        await Cancelled(cut: true);

        await Assert.That(await IsSet("r")).IsFalse();
        await Assert.That(await IsSet("next")).IsFalse();
    }
}
