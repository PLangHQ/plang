using app.module.crypto.code;
using Binary = global::app.type.item.binary.@this;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>Rules 13 and 14 where a secret is used, with locks of the test's own.</summary>
public partial class EncryptionTests
{
    // closes a secret into other bytes, and keeps what it was asked to close and to open
    private sealed class Recording(string name) : ILock
    {
        public string Name => name;
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }

        public readonly List<(byte[] bound, byte[] closed)> Closed = new();
        public readonly List<(byte[] bound, byte[] closed)> Opened = new();

        public Task<global::app.data.@this<Binary>> Close(Binary secret, Binary bound, global::app.actor.context.@this context)
        {
            byte[] closed = [0x5a, 0x5a, 0x5a, .. secret.Value.Select(each => (byte)(each ^ 0x5a))];
            Closed.Add((bound.Value.ToArray(), closed));
            return Task.FromResult(context.Ok<Binary>(closed));
        }

        public Task<global::app.data.@this<Binary>> Open(Binary closed, Binary bound, global::app.actor.context.@this context)
        {
            Opened.Add((bound.Value.ToArray(), closed.Value.ToArray()));
            return Task.FromResult(context.Ok<Binary>(closed.Value.Skip(3).Select(each => (byte)(each ^ 0x5a)).ToArray()));
        }
    }

    private async Task<Recording> Loaded(string name)
    {
        var mine = new Recording(name);
        await _app.Code.Register<ILock>(mine).IsSuccess();
        return mine;
    }

    private Task<global::app.data.@this> Lock(string name) => Done($"variable.set(Name=%!crypto.setting.lock%, Value=\"{name}\")");

    // each thing opened is one that was closed, with the bound it was closed with
    private static async Task AsClosed(Recording closed, Recording opened)
    {
        await Assert.That(opened.Opened).IsNotEmpty();
        foreach (var each in opened.Opened)
            await Assert.That(closed.Closed.Any(one => one.closed.SequenceEqual(each.closed) && one.bound.SequenceEqual(each.bound))).IsTrue();
    }

    [Test]
    public async Task TheKeysOwnLockOpensIt_WithTheBoundItWasClosedWith_InALaterRunToo()
    {
        var mine = await Loaded("mine");
        await Lock("mine");
        await Secret();
        await Save("secret", "order.plang");
        await Decrypt("secret");
        await AsClosed(mine, mine);
        await NextRun();
        var again = await Loaded("mine");
        var other = await Loaded("other");
        await Lock("other");

        await Load("order.plang", "got");

        await Holds("got");
        await AsClosed(mine, again);
        await Assert.That(other.Opened).IsEmpty();
    }

    // rule 14: it opens what it closed and closes nothing new
    [Test]
    [Arguments("")]
    [Arguments(", Encryption={key: \"default\"}")]
    public async Task AKeyWhoseLockIsNotTheSettings_EncryptsNothing(string key)
    {
        var mine = await Loaded("mine");
        await Lock("mine");
        await Secret();
        await Loaded("other");
        await Lock("other");

        var made = await Run($"crypto.encrypt(Value=%order%{key})");

        await Assert.That(made.Success).IsFalse();
        await Assert.That(made.Peek().IsNull).IsTrue();
        await Decrypt("secret");
        await Holds("back");
    }

    [Test]
    public async Task WithItsLockNotLoaded_AFileStaysClosed_AndItsDecryptFails()
    {
        await Loaded("mine");
        await Lock("mine");
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();

        await Load("order.plang", "got");

        await Closed("got");
        var opened = await Run("crypto.decrypt(Value=%got%)");
        await Assert.That(opened.Success).IsFalse();
        await Assert.That(opened.Peek().IsNull).IsTrue();
    }

    // rule 13
    [Test]
    public async Task ALockNamedAndNotLoaded_StopsTheFirstEncrypt_AndNoKeyIsMade()
    {
        await Done(Order);
        await Lock("mylock");

        var made = await Run("crypto.encrypt(Value=%order%)");

        await Assert.That(made.Success).IsFalse();
        await Assert.That(made.Error!.Message).Contains("mylock");
        await Lock("none");
        await Into("keys", "key.list()");
        await Assert.That(await Read("keys.count")).IsEqualTo("0");
    }
}
