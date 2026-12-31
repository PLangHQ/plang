using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encryption;

/// <summary>
/// The app's encryption keys: made, one the default, renamed, archived, unarchived, listed, and read back in a second run.
/// <c>get</c> answers the public half alone, a name never leaves the app, a secret is shown as <c>****</c>, and a key's
/// lock is the one the setting names. Each step is written in formal and run on a real app, its stores on the disk.
/// </summary>
public partial class KeyTests : System.IAsyncDisposable
{
    private const string Module = "key";

    private readonly string _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-key-" + System.Guid.NewGuid().ToString("N")[..10]);
    private readonly List<global::app.@this> _apps = new();
    private global::app.@this _app = null!;

    public KeyTests()
    {
        System.IO.Directory.CreateDirectory(_dir);
        _app = App("first");
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        foreach (var app in _apps) await app.DisposeAsync();
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    // an app in the folder named, a new run of it when one was there before
    private global::app.@this App(string folder)
    {
        var path = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, folder)).FullName;
        var app = global::PLang.Tests.Root.App(path);
        _apps.Add(app);
        return app;
    }

    // the first app's run ends, and the next begins on its folder
    private async Task NextRun()
    {
        await _app.DisposeAsync();
        _apps.Remove(_app);
        _app = App("first");
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    private async Task<global::app.data.@this> Run(string formal) => await (await Ctx.Action(formal)).Start(Ctx);

    private async Task<global::app.data.@this> Done(string formal)
    {
        var result = await Run(formal);
        await Assert.That(result.Success).IsTrue().Because($"{formal} → {result.Error?.Key}: {result.Error?.Message}");
        return result;
    }

    // one of the key module's actions, its answer in %name%
    private async Task<global::app.data.@this> Into(string name, string action)
    {
        var result = await Done($"{Module}.{action}");
        await Ctx.Variable.Set(name, result);
        return result;
    }

    // what a path reads, as text; null when there is nothing there
    private async Task<string?> Read(string path)
    {
        await Ctx.Variable.Set("read", null);
        await Done($"variable.set(Name=%read%, Value=%{path}%)");
        return (await (await Ctx.Variable.Get("read")).Value())?.ToString();
    }

    private async Task<List<string?>> Names(string list)
    {
        var count = int.Parse((await Read(list + ".count"))!);
        var names = new List<string?>();
        for (var at = 0; at < count; at++) names.Add(await Read($"{list}[{at}].name"));
        return names;
    }

    // the keys in use, the default first: an archived one isn't among them
    private async Task<List<string?>> Keys()
    {
        await Into("keys", "list()");
        return await Names("keys");
    }

    private async Task<string> Written(global::app.data.@this data, global::app.View view)
    {
        using var bytes = new System.IO.MemoryStream();
        await (await _app.type.list.Plang.Encode(bytes, data, Ctx, view)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
    }

    // ---- made, one the default ----

    [Test]
    public async Task TheFirstAsk_MakesOneKey_NamedDefault_AndTheNextAskAnswersIt()
    {
        await Into("a", "get()");
        await Into("b", "get()");

        await Assert.That(await Read("a.publicKey")).IsNotNull().And.IsNotEmpty();
        await Assert.That(await Read("b.publicKey")).IsEqualTo(await Read("a.publicKey"));
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "default" });
    }

    // rule 12
    [Test]
    public async Task FirstAsksAtOnce_MakeOneDefault()
    {
        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Run($"{Module}.get()"))));

        var keys = new List<string?>();
        for (var at = 0; at < answers.Length; at++)
        {
            await Assert.That(answers[at].Success).IsTrue().Because($"{answers[at].Error?.Key}: {answers[at].Error?.Message}");
            await Ctx.Variable.Set("answer" + at, answers[at]);
            keys.Add(await Read($"answer{at}.publicKey"));
        }
        await Assert.That(keys.Distinct().Count()).IsEqualTo(1);
        await Assert.That((await Keys()).Count).IsEqualTo(1);
    }

    [Test]
    public async Task ACreateWithNoName_IsNamedDefault_AndTheNameIsTakenOnce()
    {
        await Done($"{Module}.create()");

        var again = await Run($"{Module}.create()");

        await Assert.That(again.Error?.Key).IsEqualTo("DuplicateName").Because(again.Error?.Message ?? "it went on");
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "default" });
    }

    [Test]
    public async Task ANewKey_IsNotTheDefault_UnlessSaid_AndSetDefaultMovesItFirst()
    {
        await Done($"{Module}.create(Name=\"home\")");
        await Done($"{Module}.create(Name=\"work\")");
        await Assert.That((await Keys())[0]).IsEqualTo("home");

        await Done($"{Module}.create(Name=\"office\", Default=true)");
        await Assert.That((await Keys())[0]).IsEqualTo("office");

        await Done($"{Module}.setDefault(Name=\"work\")");
        await Into("d", "get()");
        await Into("w", "get(Name=\"work\")");
        await Assert.That((await Keys())[0]).IsEqualTo("work");
        await Assert.That(await Read("d.publicKey")).IsEqualTo(await Read("w.publicKey"));
    }

    [Test]
    public async Task ARenamedKey_IsTheSameKey_UnderItsNewName()
    {
        await Into("made", "create(Name=\"work\")");
        var publicKey = await Read("made.publicKey");

        await Done($"{Module}.rename(Name=\"work\", NewName=\"office\")");

        await Into("now", "get(Name=\"office\")");
        await Assert.That(await Read("now.publicKey")).IsEqualTo(publicKey);
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "office" });
        var old = await Run($"{Module}.get(Name=\"work\")");
        await Assert.That(old.Error?.Key).IsEqualTo("NotFound").Because(old.Error?.Message ?? "it went on");
    }

    [Test]
    public async Task ARenameToATakenName_IsRefused()
    {
        await Done($"{Module}.create(Name=\"home\")");
        await Done($"{Module}.create(Name=\"work\")");

        var renamed = await Run($"{Module}.rename(Name=\"work\", NewName=\"home\")");

        await Assert.That(renamed.Error?.Key).IsEqualTo("DuplicateName").Because(renamed.Error?.Message ?? "it went on");
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "home", "work" });
    }

    [Test]
    public async Task AnArchivedKey_IsNotListed_IsStillReadByName_AndUnarchivedIsInUseAgain()
    {
        await Done($"{Module}.create(Name=\"home\")");
        await Into("made", "create(Name=\"work\")");

        await Done($"{Module}.archive(Name=\"work\")");
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "home" });
        await Into("archived", "get(Name=\"work\")");
        await Assert.That(await Read("archived.publicKey")).IsEqualTo(await Read("made.publicKey"));

        await Done($"{Module}.unarchive(Name=\"work\")");
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "home", "work" });
    }

    [Test]
    public async Task TheDefaultKey_IsArchivedOnlyByForce()
    {
        await Done($"{Module}.create(Name=\"home\")");
        await Done($"{Module}.create(Name=\"work\")");

        var plain = await Run($"{Module}.archive(Name=\"home\")");
        await Assert.That(plain.Error?.Key).IsEqualTo("CannotArchiveDefault").Because(plain.Error?.Message ?? "it went on");

        await Done($"{Module}.archive(Name=\"home\", Force=true)");
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "work" });
    }

    [Test]
    public async Task AnArchivedKey_IsNotSetAsTheDefault()
    {
        await Done($"{Module}.create(Name=\"home\")");
        await Done($"{Module}.create(Name=\"work\")");
        await Done($"{Module}.archive(Name=\"work\")");

        var set = await Run($"{Module}.setDefault(Name=\"work\")");

        await Assert.That(set.Success).IsFalse();
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "home" });
    }

    [Test]
    public async Task ANameNoKeyHas_IsNotFound_AndNoKeyIsMadeForIt()
    {
        await Done($"{Module}.create(Name=\"home\")");

        var got = await Run($"{Module}.get(Name=\"nobody\")");

        await Assert.That(got.Error?.Key).IsEqualTo("NotFound").Because(got.Error?.Message ?? "it went on");
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "home" });
    }

    // ---- where a key, its id and its secrets come from ----

    // rules 2 and 11
    [Test]
    public async Task AKeyAndItsId_ComeFromTheMachine_WhateverTheProgramSetsGuidTo()
    {
        await Done("variable.set(Name=%GUID%, Value=\"11111111-1111-1111-1111-111111111111\")");

        await Into("a", "create(Name=\"home\")");
        await Into("b", "create(Name=\"work\")");

        var (a, b) = (await Read("a.id"), await Read("b.id"));
        await Assert.That(a).IsNotNull().And.IsNotEmpty();
        await Assert.That(a).IsNotEqualTo(b);
        await Assert.That(a).DoesNotContain("11111111-1111");
        await Assert.That(await Read("a.publicKey")).IsNotEqualTo(await Read("b.publicKey"));
    }

    // rule 2
    [Test]
    public async Task TwoAppsKeysOfOneName_HaveIdsOfTheirOwn()
    {
        await Into("mine", "create(Name=\"work\")");
        var mine = await Read("mine.id");
        _app = App("second");

        await Into("theirs", "create(Name=\"work\")");

        await Assert.That(await Read("theirs.id")).IsNotEqualTo(mine);
        await Assert.That(mine).IsNotEqualTo("work");
    }

    // ---- saved, and read back in a second run ----

    [Test]
    public async Task TheKeys_AreReadBackInASecondRun_TheDefaultAndTheArchivedAsTheyWere()
    {
        await Done($"{Module}.create(Name=\"home\")");
        await Into("made", "create(Name=\"work\")");
        await Done($"{Module}.create(Name=\"old\")");
        await Done($"{Module}.setDefault(Name=\"work\")");
        await Done($"{Module}.archive(Name=\"old\")");
        var (publicKey, id) = (await Read("made.publicKey"), await Read("made.id"));

        await NextRun();

        var inUse = await Keys();
        await Assert.That(inUse[0]).IsEqualTo("work");
        await Assert.That(inUse).IsEquivalentTo(new string?[] { "work", "home" });
        await Done($"{Module}.unarchive(Name=\"old\")");
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "work", "home", "old" });
        await Into("back", "get()");
        await Assert.That(await Read("back.publicKey")).IsEqualTo(publicKey);
        await Into("named", "get(Name=\"work\")");
        await Assert.That(await Read("named.id")).IsEqualTo(id);
    }

    // ---- what a saved key looks like on disk ----

    private string Store => System.IO.Path.Combine(_dir, "first", ".data", "setting", "data.sqlite");

    // the row of the store's table of the System's settings that holds text, with its place
    private (string key, string data) Row(string text)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Store};Pooling=False");
        connection.Open();
        var read = connection.CreateCommand();
        read.CommandText = "SELECT key, data FROM \"setting.system\"";
        using var rows = read.ExecuteReader();
        while (rows.Read())
            if (rows.GetString(1).Contains(text)) return (rows.GetString(0), rows.GetString(1));
        throw new System.InvalidOperationException($"no saved row holds {text}");
    }

    // every text a saved node holds, at any depth
    private static IEnumerable<string> Texts(JsonNode? node) => node switch
    {
        JsonObject o => o.SelectMany(each => Texts(each.Value)),
        JsonArray a => a.SelectMany(Texts),
        JsonValue v when v.TryGetValue<string>(out var text) => [text],
        _ => [],
    };

    // the saved keys' own row, without the signature around it
    private JsonNode Saved(string name)
    {
        var wire = JsonNode.Parse(Row($"\"{name}\"").data)!.AsObject();
        return wire["@schema"]?.GetValue<string>() == "signature" ? wire["value"]! : wire;
    }

    // the secrets of a key as the store holds them: each long text of the row that is not the public half. Own part and
    // pair, so two
    private List<string> Secrets(string name, string publicKey)
        => Texts(Saved(name)).Where(text => text.Length >= 40 && text.Length < 200 && text != publicKey).Distinct().ToList();

    [Test]
    public async Task ASavedKey_HoldsItsName_ItsPublicHalf_ASecretForEachPart_AndTheLockThatClosedIt()
    {
        await Into("made", "create(Name=\"work\")");
        var publicKey = (await Read("made.publicKey"))!;

        var row = Row("\"work\"").data;

        await Assert.That(JsonNode.Parse(row)!["@schema"]?.GetValue<string>()).IsEqualTo("signature");
        var texts = Texts(Saved("work")).ToList();
        await Assert.That(texts).Contains("work");
        await Assert.That(texts).Contains(publicKey);
        await Assert.That(texts).Contains(await Read("made.id") ?? "no id");
        await Assert.That(texts).Contains("none");
        await Assert.That(Secrets("work", publicKey).Count).IsGreaterThanOrEqualTo(2);
    }

    // the keys' row is the app's own setting: one written below plang without its signature is refused, never read
    [Test]
    public async Task ASavedKeyRowWithoutItsSignature_IsRefused()
    {
        await Done($"{Module}.create(Name=\"work\")");
        var (key, _) = Row("\"work\"");
        var bare = Saved("work").ToJsonString();
        await _app.DisposeAsync();
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Store};Pooling=False"))
        {
            connection.Open();
            var write = connection.CreateCommand();
            write.CommandText = "UPDATE \"setting.system\" SET data = @data WHERE key = @key";
            write.Parameters.AddWithValue("@key", key);
            write.Parameters.AddWithValue("@data", bare);
            write.ExecuteNonQuery();
        }
        await NextRun();

        var got = await Run($"{Module}.get(Name=\"work\")");

        await Assert.That(got.Error?.Key).IsEqualTo("SettingUnsigned").Because(got.Error?.Message ?? "it went on");
    }

    // ---- what leaves ----

    [Test]
    public async Task Get_AnswersThePublicHalfAlone_NoSecretAndNoName_EvenAsTheStoreWritesIt()
    {
        await Into("made", "create(Name=\"work\")");
        var publicKey = (await Read("made.publicKey"))!;
        var secrets = Secrets("work", publicKey);
        await Assert.That(secrets.Count).IsGreaterThanOrEqualTo(2);

        var got = await Done($"{Module}.get(Name=\"work\")");

        var written = await Written(got, global::app.View.Store);
        await Assert.That(written).Contains(publicKey);
        await Assert.That(written).DoesNotContain("\"work\"");
        foreach (var secret in secrets) await Assert.That(written).DoesNotContain(secret);
    }

    // rule 15, and decision 6: a name is in nothing that goes out
    [Test]
    public async Task NothingThatGoesOut_HoldsAKeysNameOrSecret()
    {
        await Into("made", "create(Name=\"work\")");
        var secrets = Secrets("work", (await Read("made.publicKey"))!);
        var listed = await Into("keys", "list()");

        foreach (var data in new[] { await Ctx.Variable.Get("made"), listed })
        {
            var sent = await Written(data, global::app.View.Out);
            await Assert.That(sent).DoesNotContain("\"work\"");
            foreach (var view in new[] { global::app.View.Out, global::app.View.Snapshot, global::app.View.Debug })
            {
                var written = await Written(data, view);
                foreach (var secret in secrets) await Assert.That(written).DoesNotContain(secret);
            }
        }
    }

    [Test]
    public async Task ADumpOfAKey_ShowsItsSecretsAsStars()
    {
        await Into("made", "create(Name=\"work\")");

        var dumped = await Written(await Ctx.Variable.Get("made"), global::app.View.Debug);

        await Assert.That(dumped).Contains("****");
    }

    // ---- the lock ----

    private Task<global::app.data.@this> Lock(string name) => Done($"variable.set(Name=%!crypto.setting.lock%, Value=\"{name}\")");

    // rule 13: one that is named and not loaded stops the step, and nothing falls back to none
    [Test]
    public async Task ALockNamedAndNotLoaded_StopsTheCreate_AndNothingIsSaved()
    {
        await Done($"{Module}.create(Name=\"home\")");
        await Lock("mylock");

        var made = await Run($"{Module}.create(Name=\"work\")");

        await Assert.That(made.Success).IsFalse();
        await Assert.That(made.Error!.Message).Contains("mylock");
        await Lock("none");
        await Assert.That(await Keys()).IsEquivalentTo(new string?[] { "home" });
    }

    // rule 13
    [Test]
    public async Task ALockNamedAndNotLoaded_StopsTheFirstAskToo()
    {
        await Lock("mylock");

        var got = await Run($"{Module}.get()");

        await Assert.That(got.Success).IsFalse();
        await Assert.That(got.Error!.Message).Contains("mylock");
        await Lock("none");
        await Assert.That(await Keys()).IsEmpty();
    }

    // rule 14, as far as stage 1 goes: the setting says what locks a new key; a saved one is opened by its own
    [Test]
    public async Task AKeySavedUnderAnotherLock_IsStillReadWhateverTheSettingSays()
    {
        await Into("made", "create(Name=\"work\")");
        var publicKey = await Read("made.publicKey");
        await NextRun();
        await Lock("mylock");

        await Into("back", "get(Name=\"work\")");

        await Assert.That(await Read("back.publicKey")).IsEqualTo(publicKey);
    }

    // rule 13
    [Test]
    public async Task CodeSetDefault_ChoosesNoLock()
    {
        // refused either way: a lock is no kind of code there is to choose, or the choosing answers that it can't
        bool refused;
        try { refused = !(await Run("code.setDefault(Name=\"none\", Type=\"lock\")")).Success; }
        catch (System.InvalidOperationException) { refused = true; }

        await Assert.That(refused).IsTrue();
        await Done($"{Module}.create(Name=\"work\")");
        await Assert.That(Texts(Saved("work"))).Contains("none");
    }
}
