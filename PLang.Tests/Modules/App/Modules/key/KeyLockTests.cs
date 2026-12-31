using System.Security.Cryptography;
using app.module.crypto.code;
using Binary = global::app.type.item.binary.@this;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace PLang.Tests.App.Modules.encryption;

/// <summary>What a key hands its lock: bound to the pair it is a secret of, and gone from memory once it is
/// closed.</summary>
public class KeyLockTests : variable.NeverSetFixture
{
    // keeps the very values it was handed, not copies of them
    private sealed class Keeping(bool refuses = false) : ILock
    {
        public string Name => "keeping";
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }

        public readonly List<(Binary secret, byte[] copy, byte[] bound)> Handed = new();

        public Task<global::app.data.@this<Binary>> Close(Binary secret, Binary bound, global::app.actor.context.@this context)
        {
            Handed.Add((secret, secret.Value.ToArray(), bound.Value.ToArray()));
            return Task.FromResult(refuses
                ? context.Error<Binary>(new global::app.error.@this("this lock is shut", "LockShut", 500))
                : context.Ok<Binary>(secret.Value.Select(each => (byte)(each ^ 0x5a)).ToArray()));
        }

        public Task<global::app.data.@this<Binary>> Open(Binary closed, Binary bound, global::app.actor.context.@this context)
            => Task.FromResult(context.Error<Binary>(new global::app.error.@this("this lock opens nothing", "LockShut", 500)));
    }

    private async Task<(Keeping used, global::app.data.@this made)> Made(bool refuses = false)
    {
        var keeping = new Keeping(refuses);
        await App.Code.Register<ILock>(keeping).IsSuccess();
        return (keeping, await Run("variable.set(Name=%!crypto.setting.lock%, Value=\"keeping\")", "key.create(Name=\"home\")"));
    }

    private static bool Holds(byte[] bytes, byte[] part) => bytes.AsSpan().IndexOf(part) >= 0;

    // a public half swapped in the saved row, or its kind, is then bound to nothing the lock closed
    [Test]
    public async Task ASecret_IsBoundToItsPublicHalf_AndToThePairsKind()
    {
        var (keeping, made) = await Made();
        await made.IsSuccess();
        var key = (await made.Value<Key>())!;

        await Assert.That(keeping.Handed.Count).IsEqualTo(2);
        foreach (var (_, _, bound) in keeping.Handed)
        {
            await Assert.That(Holds(bound, SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key.PublicKey)))).IsTrue();
            await Assert.That(Holds(bound, System.Text.Encoding.UTF8.GetBytes("xwing-11"))).IsTrue();
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ASecretsPlainBytes_AreWiped_OnceItsLockHasAnswered(bool refuses)
    {
        var (keeping, made) = await Made(refuses);

        await Assert.That(made.Success).IsEqualTo(!refuses).Because(made.Error?.Message ?? "it went on");
        await Assert.That(keeping.Handed).IsNotEmpty();
        foreach (var (secret, copy, _) in keeping.Handed)
        {
            await Assert.That(copy.Any(each => each != 0)).IsTrue();
            await Assert.That(secret.Value.All(each => each == 0)).IsTrue();
        }
    }

    // plang's own lock answers the bytes it was handed: they are written before they are wiped
    [Test]
    public async Task ASecretThatNoneClosed_IsKeptWhole()
    {
        await (await Run("key.create(Name=\"home\")")).IsSuccess();

        var setting = await App.actor.list.System.Setting.Get<global::app.module.key.setting.@this>();
        var row = setting.Key.Items(App.actor.list.System.Context).Single();
        var key = (Key)(await row.Value())!;

        foreach (var kept in new[] { key.Secret, key.PrivateKey })
        {
            var bytes = System.Buffers.Text.Base64Url.DecodeFromChars(kept!.Characters);
            await Assert.That(bytes.Length).IsEqualTo(32);
            await Assert.That(bytes.Any(each => each != 0)).IsTrue();
        }
    }
}
