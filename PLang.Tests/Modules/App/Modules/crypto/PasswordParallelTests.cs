using Binary = global::app.type.item.binary.@this;
using Context = global::app.actor.context.@this;
using IEncryption = global::app.module.key.code.IEncryption;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>How many passwords are worked out at once (<c>%!crypto.setting.argon2id.parallel%</c>): each asker goes in when
/// fewer are at work than its own number, whatever number another asker has.</summary>
public class PasswordParallelTests : System.IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/test").Testing();
    // its own: an app's provider is its maker's, so every test's app counts at the same one
    private readonly IEncryption _keys = new global::app.module.key.code.Default();
    private Context User => _app.actor.list.User.Context;
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    // a context whose setting says parallel
    private Context Asker(int parallel, System.Threading.CancellationToken cancellation = default)
    {
        var context = User.Child(User.Actor!, cancellation);
        context.Setting.Set(context.Setting.Address(typeof(global::app.module.crypto.setting.@this), "argon2id.parallel"), context.Ok(parallel));
        return context;
    }

    // one password worked out for the asker: a moment's work, or with passes said, that many over 256 MiB, ten of which
    // take a second or more
    private Task<global::app.data.@this<Binary>> Work(Context asker, int? passes = null)
        => _keys.Derive("password"u8.ToArray(), new byte[16], passes == null ? 19456 : 262144, passes ?? 2, asker);

    [Test]
    public async Task AskersAtOneAndAtTwoTakingTurns_NeverMakeRoomForTheOneAtOne()
    {
        var one = Asker(1);
        var two = Asker(2);
        // each asker's setting is read once, so that an ask below goes in, or waits, before the next is made
        await (await Work(one)).IsSuccess();
        await (await Work(two)).IsSuccess();

        var slow = Work(one, passes: 10);
        var beside = Work(two);
        // work enough that it can't end first by the moment between the slow one's leaving and its answer
        var waiting = Work(one, passes: 3);
        var after = Work(two);

        // an asker at two goes in beside the slow one; the one at one waits until none is at work
        await Assert.That(await Task.WhenAny(slow, beside) == beside).IsTrue().Because("two at two are at work together");
        await Assert.That(await Task.WhenAny(slow, waiting) == slow).IsTrue().Because("one at one went in while another was at work");
        foreach (var work in new[] { slow, beside, waiting, after }) await (await work).IsSuccess();
    }

    [Test]
    public async Task AWaitThatIsCancelled_TakesNoPlace()
    {
        using var stop = new System.Threading.CancellationTokenSource();
        var one = Asker(1);
        var stopped = Asker(1, stop.Token);
        await (await Work(one)).IsSuccess();
        await (await Work(stopped)).IsSuccess();

        var slow = Work(one, passes: 10);
        var waiting = Work(stopped);
        stop.Cancel();

        await Assert.That(async () => await waiting).Throws<System.OperationCanceledException>();
        await (await slow).IsSuccess();

        await (await Work(Asker(1)).WaitAsync(System.TimeSpan.FromSeconds(30))).IsSuccess();
    }
}
