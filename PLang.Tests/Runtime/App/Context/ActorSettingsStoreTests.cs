using app.actor.context;
using app.type.item.variable;

namespace PLang.Tests.App.Context;

/// <summary>
/// Coverage for the app-level SettingsStore. Per-actor allocation was dead drift
/// — only System's store ever had real consumers. After stage 13's settings
/// rework, there's a single shared <c>app.store</c> backed by
/// <c>.data/data.sqlite</c> (or in-memory under Testing).
/// </summary>
public class ActorSettingsStoreTests
{
    private string _testDir = null!;

    [Before(Test)]
    public void Setup()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "plang_test_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_testDir);
    }

    [After(Test)]
    public void Cleanup()
    {
        try { Directory.Delete(_testDir, true); } catch { }
    }

    [Test]
    public async Task SettingsStore_DuringBuilding_PersistsAcrossEngineInstances()
    {
        // Build mode → on-disk data.sqlite — survives App lifetime so
        // LLM cache and other persistent system data live across builds.
        await using (var engine = new global::app.@this(_testDir, global::PLang.Tests.Parent.Actor).TestSigning())
        {
            engine.Build = new global::app.module.build.@this(engine.actor.list.System.Context);
            await engine.store.Set("LlmCache", "testkey", engine.actor.list.User.Context.Ok("cached_response"));
        }

        await using (var engine2 = new global::app.@this(_testDir, global::PLang.Tests.Parent.Actor).TestSigning())
        {
            engine2.Build = new global::app.module.build.@this(engine2.actor.list.System.Context);
            var result = await engine2.store.Get<global::app.type.item.@this>("LlmCache", "testkey");
            await Assert.That((await result.Value())).IsNotNull();
            await Assert.That((await result.Value())!.ToString()).IsEqualTo("cached_response");
        }
    }

    [Test]
    public async Task SettingsStore_DuringTesting_IsolatedPerEngineInstance()
    {
        // During testing, the store is in-memory scoped by App.Id so per-test
        // Apps never share state. SQLite's shared-cache merges in-memory dbs
        // with identical DataSource names, so the App.Id scoping is load-bearing.
        await using (var engine = new global::app.@this(_testDir, global::PLang.Tests.Parent.Actor).TestSigning())
        {
            await engine.test.list.Open();
            await engine.store.Set("LlmCache", "testkey", engine.actor.list.User.Context.Ok("cached_response"));
        }

        await using (var engine2 = new global::app.@this(_testDir, global::PLang.Tests.Parent.Actor).TestSigning())
        {
            await engine2.test.list.Open();
            var result = await engine2.store.Get<global::app.type.item.@this>("LlmCache", "testkey");
            // A missing key yields an empty value (the plang null/absent citizen),
            // never C# null — assert emptiness the plang way, not TUnit IsNull.
            await Assert.That((await result.Value())!.IsTruthy()).IsFalse();
        }
    }

    [Test]
    public async Task SettingsStore_Identity_RoundTripsViaGetOfIdentity()
    {
        // The seam every module author uses: store an Identity, read it back typed.
        // The store persists the Store view and hands back a Data<Identity> face; the typed lift (.Value())
        // reconstructs the item. The private key the identity held in memory is no written member: read back, it
        // has none (an app keeps keys in their own row).
        await using var engine = new global::app.@this(_testDir, global::PLang.Tests.Parent.Actor).TestSigning();
        await engine.test.list.Open();

        var context = engine.actor.list.User.Context;
        var original = new global::app.module.identity.Identity("work", context.Text("priv-xyz"),
            engine.type.list[typeof(global::app.module.identity.Identity)]) { PublicKey = "pub-abc" };
        await engine.store.Set("identity", "work",
            new Data("work", original, context: engine.actor.list.User.Context));

        var data   = await engine.store.Get<global::app.module.identity.Identity>("identity", "work");
        var loaded = await data.Value();

        await Assert.That((object?)loaded).IsNotNull();
        await Assert.That(loaded!.Name).IsEqualTo("work");
        await Assert.That(loaded.PublicKey).IsEqualTo("pub-abc");
        await Assert.That((await loaded.Key(context)).Error?.Key).IsEqualTo("NoPrivateKey");
    }
}
