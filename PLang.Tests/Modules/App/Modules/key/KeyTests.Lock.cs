using app.module.crypto.code;
using Binary = global::app.type.item.binary.@this;

namespace PLang.Tests.App.Modules.encryption;

/// <summary>
/// Rule 14, with locks of the test's own, each keeping what it was asked to close and to bind: a new setting locks new
/// keys, a saved one stays under the lock that closed it, and what a lock is bound to names the lock, the key and which of
/// its two secrets it is.
/// </summary>
public partial class KeyTests
{
    // closes a secret into other bytes, so the store can be asked which of the two it holds
    private sealed class Recording(string name, bool refuses = false) : ILock
    {
        public string Name => name;
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }

        public readonly List<(byte[] secret, byte[] bound, byte[] closed)> Closed = new();

        public Task<global::app.data.@this<Binary>> Close(Binary secret, Binary bound, global::app.actor.context.@this context)
        {
            if (refuses)
                return Task.FromResult(context.Error<Binary>(new global::app.error.@this("this lock is shut", "LockShut", 500)));
            byte[] closed = [0x5a, 0x5a, 0x5a, .. secret.Value.Select(each => (byte)(each ^ 0x5a))];
            Closed.Add((secret.Value.ToArray(), bound.Value.ToArray(), closed));
            return Task.FromResult(context.Ok<Binary>(closed));
        }

        public Task<global::app.data.@this<Binary>> Open(Binary open, Binary bound, global::app.actor.context.@this context)
        {
            var match = Closed.FirstOrDefault(each => each.closed.SequenceEqual(open.Value) && each.bound.SequenceEqual(bound.Value));
            return Task.FromResult(match.secret != null ? context.Ok<Binary>(match.secret)
                : context.Error<Binary>(new global::app.error.@this("this lock closed no such thing", "LockShut", 500)));
        }
    }

    // a lock of the test's own, loaded into the app
    private async Task<Recording> Loaded(string name, bool refuses = false)
    {
        var mine = new Recording(name, refuses);
        await _app.Code.Register<ILock>(mine).IsSuccess();
        return mine;
    }

    // bytes as a saved row could write them, one spelling for both base64 alphabets
    private static string Written(byte[] bytes) => Plain(System.Convert.ToBase64String(bytes));
    private static string Plain(string text) => text.Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private List<string> SavedTexts(string name) => Texts(Saved(name)).Select(Plain).ToList();

    private static bool Holds(byte[] bytes, string text)
        => bytes.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(text)) >= 0;

    [Test]
    public async Task ASavedKey_HoldsWhatItsLockClosed_NeverTheSecret_AndNamesTheLock()
    {
        var mine = await Loaded("mine");
        await Lock("mine");

        await Done($"{Module}.create(Name=\"work\")");

        await Assert.That(mine.Closed.Count).IsEqualTo(2);
        var texts = SavedTexts("work");
        await Assert.That(texts).Contains("mine");
        foreach (var (secret, _, closed) in mine.Closed)
        {
            await Assert.That(texts).Contains(Written(closed));
            await Assert.That(texts).DoesNotContain(Written(secret));
        }
    }

    // bound into what is closed: the lock's name and the key's id, and which of the two secrets, so none opens as another
    [Test]
    public async Task WhatALockIsBoundTo_NamesTheLockAndTheKey_AndDiffersForEverySecret()
    {
        var mine = await Loaded("mine");
        await Lock("mine");

        await Into("home", "create(Name=\"home\")");
        await Into("work", "create(Name=\"work\")");

        var (home, work) = ((await Read("home.id"))!, (await Read("work.id"))!);
        await Assert.That(mine.Closed.Count).IsEqualTo(4);
        foreach (var (_, bound, _) in mine.Closed)
        {
            await Assert.That(Holds(bound, "mine")).IsTrue();
            await Assert.That(Holds(bound, home) != Holds(bound, work)).IsTrue();
        }
        await Assert.That(mine.Closed.Count(each => Holds(each.bound, home))).IsEqualTo(2);
        await Assert.That(mine.Closed.Select(each => System.Convert.ToHexString(each.bound)).Distinct().Count()).IsEqualTo(4);
    }

    [Test]
    public async Task ANewSetting_LocksNewKeysOnly()
    {
        var mine = await Loaded("mine");
        await Lock("mine");
        await Done($"{Module}.create(Name=\"home\")");
        var other = await Loaded("other");
        await Lock("other");

        await Done($"{Module}.create(Name=\"work\")");

        await Assert.That(mine.Closed.Count).IsEqualTo(2);
        await Assert.That(other.Closed.Count).IsEqualTo(2);
        var texts = SavedTexts("home");
        await Assert.That(texts).Contains("mine");
        foreach (var each in mine.Closed.Concat(other.Closed)) await Assert.That(texts).Contains(Written(each.closed));
    }

    // a change to the list saves the row again: a key already locked is written as it was, never locked anew
    [Test]
    [Arguments("rename(Name=\"home\", NewName=\"house\")")]
    [Arguments("setDefault(Name=\"home\")")]
    [Arguments("archive(Name=\"home\", Force=true)")]
    public async Task AKeyAlreadyLocked_KeepsItsLock_WhenTheListIsSavedAgain(string change)
    {
        // the only key in use is never archived
        if (change.StartsWith("archive")) await Done($"{Module}.create(Name=\"spare\")");
        var mine = await Loaded("mine");
        await Lock("mine");
        await Done($"{Module}.create(Name=\"home\")");
        var other = await Loaded("other");
        await Lock("other");

        await Done($"{Module}.{change}");

        await Assert.That(other.Closed).IsEmpty();
        await Assert.That(mine.Closed.Count).IsEqualTo(2);
        var texts = SavedTexts(change.StartsWith("rename") ? "house" : "home");
        await Assert.That(texts).Contains("mine");
        foreach (var (secret, _, closed) in mine.Closed)
        {
            await Assert.That(texts).Contains(Written(closed));
            await Assert.That(texts).DoesNotContain(Written(secret));
        }
    }

    // a second run changes the list under another lock: what the first run's lock closed is still what is saved
    [Test]
    public async Task AKeyFromAnEarlierRun_IsSavedAsItsOwnLockClosedIt()
    {
        var mine = await Loaded("mine");
        await Lock("mine");
        await Done($"{Module}.create(Name=\"home\")");
        var closed = mine.Closed.Select(each => Written(each.closed)).ToList();
        await NextRun();
        await Loaded("mine");

        await Done($"{Module}.create(Name=\"work\")");

        var texts = SavedTexts("home");
        await Assert.That(closed.Count).IsEqualTo(2);
        foreach (var each in closed) await Assert.That(texts).Contains(each);
    }

    // a lock that can't close a secret: the step's error is the lock's, and nothing is saved
    [Test]
    public async Task ALockThatCantClose_StopsTheStepWithItsError_AndNothingIsSaved()
    {
        await Done($"{Module}.create(Name=\"home\")");
        await Loaded("shut", refuses: true);
        await Lock("shut");

        var made = await Run($"{Module}.create(Name=\"work\")");

        await Assert.That(made.Error?.Key).IsEqualTo("LockShut").Because(made.Error?.Message ?? "it went on");
        await Lock("none");
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "home" });
    }
}
