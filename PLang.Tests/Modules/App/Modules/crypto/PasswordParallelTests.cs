using Binary = global::app.type.item.binary.@this;
using Context = global::app.actor.context.@this;
using IEncryption = global::app.module.key.code.IEncryption;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>How many passwords are worked out at once (<c>%!crypto.setting.password.parallel%</c>): each asker goes in when
/// fewer are at work than its own number, whatever number another asker has.</summary>
public class PasswordParallelTests : System.IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/test").Testing();
    private Context User => _app.actor.list.User.Context;
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    // a context whose setting says parallel
    private Context Asker(int parallel, System.Threading.CancellationToken cancellation = default)
    {
        var context = User.Child(User.Actor!, cancellation);
        context.Setting.Set(context.Setting.Address(typeof(global::app.module.crypto.setting.@this), "password.parallel"), context.Ok(parallel));
        return context;
    }

    // one password worked out for the asker: a slow one takes a second or more, a quick one a moment
    private Task<global::app.data.@this<Binary>> Work(Context asker, bool slow = false)
    {
        var (keys, _) = _app.Code.Get<IEncryption>();
        return keys!.Derive("password"u8.ToArray(), new byte[16], slow ? 262144 : 19456, slow ? 10 : 2, asker);
    }

    [Test]
    public async Task AskersAtOneAndAtTwoTakingTurns_NeverMakeRoomForTheOneAtOne()
    {
        var one = Asker(1);
        var two = Asker(2);
        var slow = Work(one, slow: true);

        // one is at work: an asker at two goes in beside it, again and again, and the one at one waits
        await (await Work(two)).IsSuccess();
        var waiting = Work(one);
        await (await Work(two)).IsSuccess();
        await (await Work(two)).IsSuccess();
        await Assert.That(slow.IsCompleted).IsFalse().Because("the slow one must still be at work for the test to say anything");
        var first = await Task.WhenAny(slow, waiting);

        await Assert.That(first == slow).IsTrue().Because("one at one went in while another was at work");
        await (await waiting).IsSuccess();
    }

    [Test]
    public async Task AWaitThatIsCancelled_TakesNoPlace()
    {
        using var stop = new System.Threading.CancellationTokenSource();
        var slow = Work(Asker(1), slow: true);
        var waiting = Work(Asker(1, stop.Token));
        stop.Cancel();

        await Assert.That(async () => await waiting).Throws<System.OperationCanceledException>();
        await Assert.That(slow.IsCompleted).IsFalse();
        await (await slow).IsSuccess();

        await (await Work(Asker(1)).WaitAsync(System.TimeSpan.FromSeconds(30))).IsSuccess();
    }
}
