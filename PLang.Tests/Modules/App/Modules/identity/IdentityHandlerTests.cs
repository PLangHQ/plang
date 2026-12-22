using app.actor.context;
using app.type.item.variable;
using app.module.identity;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.identity;

[NotInParallel]
public class IdentityHandlerTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_identity_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Root.App(_tempDir).TestSigning();
    }

    [After(Test)]
    public void Cleanup()
    {
        try
        {
            _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
            if (System.IO.Directory.Exists(_tempDir))
                System.IO.Directory.Delete(_tempDir, true);
        }
        catch { /* best effort cleanup */ }
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    // The answer failed with `key`; any other answer names the exception it holds whole and the sqlite library this run
    // loaded, as Succeeded does.
    private static async Task Refused(global::app.data.@this data, string key)
    {
        var exception = data.Error?.Exception is { } ex ? "\n" + ex : "";
        var sqlite = typeof(Microsoft.Data.Sqlite.SqliteConnection).Assembly.Location;
        await Assert.That(data.Error?.Key).IsEqualTo(key)
            .Because($"answered [{data.Error?.Key}] {data.Error?.Message}{exception}\nsqlite: {sqlite}");
    }

    // The answer succeeded; a failure names the exception it holds whole (its type, message, inner exceptions, stack)
    // and the sqlite library this run loaded, so a red from the store says what was running.
    private static async Task Succeeded(global::app.data.@this data)
    {
        var exception = data.Error?.Exception is { } ex ? "\n" + ex : "";
        var sqlite = typeof(Microsoft.Data.Sqlite.SqliteConnection).Assembly.Location;
        await Assert.That(data.Success).IsTrue()
            .Because($"Data failed: [{data.Error?.Key}] {data.Error?.Message}{exception}\nsqlite: {sqlite}");
    }

    // the app's identity setting: its identities in use, the first the default, and the archived ones
    private async Task<global::app.module.identity.setting.@this> Identities(PLangEngine? app = null)
        => await (app ?? _app).actor.list.System.Setting.Get<global::app.module.identity.setting.@this>();

    // the name of the first identity in use: the default, the one the app signs as
    private async Task<string?> FirstName(PLangEngine? app = null)
        => ((await Identities(app)).Identity.Items((app ?? _app).actor.list.System.Context).FirstOrDefault()?.Peek() as Identity)?.Name;

    // the app already holds its identity, "main": the first identity is the default, so what a test creates after it
    // is not
    private async Task Main()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"main" };
        await create.Attach(null, Ctx);
        await Succeeded((await create.Start()));
    }

    // when an identity was created is the machine's time, whatever the program sets %NowUtc% to
    [Test]
    public async Task Create_CreatedIsTheMachinesTime_WhateverNowUtcIsSetTo()
    {
        await Main();
        await Ctx.SetNowUtc(new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero));

        var before = DateTimeOffset.UtcNow;
        var created = await Make.Action(Ctx, "identity", "create", ("Name", "work")).Start(Ctx);
        var after = DateTimeOffset.UtcNow;

        await Succeeded(created);
        await Assert.That(((Identity)(await created.Value())!).Created!.Value).IsBetween(before, after);
    }

    // whether the identity named is among the archived ones
    private async Task<bool> IsArchived(string name)
        => (await Identities()).Archived.Items(Ctx).Any(row => row.Peek() is Identity identity && identity.Name == name);

    // --- the app's identities: the system actor's row ---

    // The identity created in one App is the one the next App on the same root reads — asked from a user
    // context too, since the app's identities are the system's. The user's own identity setting holds none.
    [Test]
    public async Task Identity_IsReadByTheNextApp_AsTheSystemsRow()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_id_row_" + Guid.NewGuid().ToString("N")[..8]);
        string key;
        await using (var first = global::PLang.Tests.Root.App(root))
        {
            var ctx = first.actor.list.System.Context;
            var create = new Create(ctx) { Name = (global::app.type.item.text.@this)"keeper", Default = (global::app.type.item.@bool.@this)true };
            await create.Attach(null, ctx);
            var made = await create.Start();
            await Succeeded(made);
            key = ((Identity)(await made.Value())!).PublicKey;
        }

        await using var next = global::PLang.Tests.Root.App(root);
        var user = next.actor.list.User.Context;
        var get = new Get(user);
        await get.Attach(null, user);
        var got = await get.Start();
        await Succeeded(got);
        var read = (Identity)(await got.Value())!;
        await Assert.That(read.PublicKey).IsEqualTo(key);
        // every member is init-only, and each reads back from the row
        await Assert.That(read.Name).IsEqualTo("keeper");
        await Assert.That(read.Secret).IsNotNull();
        await Assert.That(read.Created).IsNotNull();

        await next.actor.list.User.Setting.Load();
        await Assert.That((await next.actor.list.User.Setting.Get<global::app.module.identity.setting.@this>()).Identity.CountRaw).IsEqualTo(0);
    }

    // --- create ---

    [Test]
    public async Task Create_GeneratesValidEd25519KeyPair()
    {
        // This test validates the ACTUAL ed25519 keypair (32-byte base64), so it needs the
        // real signing provider — not the class fixture's test-signing. Own real app, own key.
        await using var realApp = global::PLang.Tests.Root.App(System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "plang_id_real_" + Guid.NewGuid().ToString("N")[..8]));
        var realCtx = realApp.actor.list.System.Context;
        var handler = new Create(realCtx) { Name = (global::app.type.item.text.@this)"test", Default = (global::app.type.item.@bool.@this)true };
        await handler.Attach(null, realCtx);
        var result = await handler.Start();
        await Succeeded(result);
        // the identity writes no key; the key pair is the one the key row holds
        Identity? identity = null;
        foreach (var row in (await realApp.actor.list.System.Setting.Get<global::app.module.identity.setting.@this>()).Identity.Items(realCtx))
            if ((await row.Value()) is Identity stored && stored.Name == "test") identity = stored;
        await Assert.That(identity).IsNotNull();
        await Assert.That(identity!.PublicKey).IsNotNull();
        var privateKey = await StoredKey("test", realApp);
        await Assert.That(privateKey).IsNotEqualTo("");

        // Base64-decodable, correct lengths (32 bytes each for Ed25519)
        var pubBytes = System.Buffers.Text.Base64Url.DecodeFromChars(identity.PublicKey);
        var privBytes = Convert.FromBase64String(privateKey);
        await Assert.That(pubBytes.Length).IsEqualTo(32);
        await Assert.That(privBytes.Length).IsEqualTo(32);
    }

    [Test]
    public async Task Create_DefaultFalse_IsNotDefault()
    {
        await Main();
        var handler = new Create(Ctx) { Name = (global::app.type.item.text.@this)"test", Default = (global::app.type.item.@bool.@this)false };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        await Assert.That(await FirstName()).IsNotEqualTo("test");
    }

    [Test]
    public async Task Create_DefaultTrue_BecomesDefault()
    {
        var handler = new Create(Ctx) { Name = (global::app.type.item.text.@this)"test", Default = (global::app.type.item.@bool.@this)true };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        await Assert.That(await FirstName()).IsEqualTo("test");
    }

    [Test]
    public async Task Create_DefaultTrue_ClearsPreviousDefault()
    {
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"first", Default = (global::app.type.item.@bool.@this)true };
        await h1.Attach(null, Ctx);
        await h1.Start();

        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"second", Default = (global::app.type.item.@bool.@this)true };
        await h2.Attach(null, Ctx);
        await h2.Start();

        // the second is the first in use now, and the first is still in use, no longer first
        await Assert.That(await FirstName()).IsEqualTo("second");
        var __ia0 = new Get(Ctx) { Name = (global::app.type.item.text.@this)"first" };
        await __ia0.Attach(null, Ctx);
        await Succeeded((await __ia0.Start()));
        await Assert.That(await IsArchived("first")).IsFalse();
    }

    [Test]
    public async Task Create_StoresInSystemDataSource()
    {
        var handler = new Create(Ctx) { Name = (global::app.type.item.text.@this)"stored", Default = (global::app.type.item.@bool.@this)false };
        await handler.Attach(null, Ctx);
        await handler.Start();

        var __ia2 = new Get(Ctx) { Name = (global::app.type.item.text.@this)"stored" };
        await __ia2.Attach(null, Ctx);
        var loadResult = await __ia2.Start();
        await Succeeded(loadResult);
        var loaded = (await loadResult.Value()) as Identity;
        await Assert.That(loaded!.Name).IsEqualTo("stored");
    }

    [Test]
    public async Task Create_DuplicateName_ReturnsError()
    {
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"dup", Default = (global::app.type.item.@bool.@this)false };
        await h1.Attach(null, Ctx);
        await Succeeded(await h1.Start());

        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"dup", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, Ctx);
        var result = await h2.Start();
        await result.IsFailure();
        await Refused(result, "DuplicateName");
    }

    [Test]
    public async Task Create_DuplicateArchivedName_ReturnsError()
    {
        // Create and archive — after another, since an app's first identity is its default, which can't be archived
        var first = new Create(Ctx) { Name = (global::app.type.item.text.@this)"main", Default = (global::app.type.item.@bool.@this)false };
        await first.Attach(null, Ctx);
        await Succeeded(await first.Start());

        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"archived", Default = (global::app.type.item.@bool.@this)false };
        await h1.Attach(null, Ctx);
        await Succeeded(await h1.Start());

        var archiveH = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"archived" };
        await archiveH.Attach(null, Ctx);
        await Succeeded(await archiveH.Start());

        // Try to create with same name — should fail
        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"archived", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, Ctx);
        var result = await h2.Start();
        await result.IsFailure();
        await Refused(result, "DuplicateName");
    }

    [Test]
    public async Task Create_EmptyOrWhitespaceName_ReturnsError()
    {
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"", Default = (global::app.type.item.@bool.@this)false };
        await h1.Attach(null, Ctx);
        var result1 = await h1.Start();
        await result1.IsFailure();
        await Refused(result1, "ValidationError");

        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"   ", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, Ctx);
        var result2 = await h2.Start();
        await result2.IsFailure();
        await Refused(result2, "ValidationError");
    }

    // --- get ---

    [Test]
    public async Task Get_NonExistentName_ReturnsError()
    {
        var handler = new Get(Ctx) { Name = (global::app.type.item.text.@this)"nosuch" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsFailure();
        await Refused(result, "NotFound");
    }

    [Test]
    public async Task Get_NullName_AfterNonDefaultCreates_AnswersTheFirstCreated()
    {
        // Create two non-default identities on a fresh app: the first identity is the default, whatever the step said
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"a", Default = (global::app.type.item.@bool.@this)false };
        await h1.Attach(null, Ctx);
        await Succeeded((await h1.Start()));
        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"b", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, Ctx);
        await h2.Start();

        // Get(null) answers the first in use: the first created, and no 'default' made beside it
        var handler = new Get(Ctx) { Name = null };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        var identity = (await result.Value()) as Identity;
        await Assert.That(identity!.Name).IsEqualTo("a");
        await Assert.That(await FirstName()).IsEqualTo("a");
        await Assert.That((await Identities()).Identity.CountRaw).IsEqualTo(2);
    }

    [Test]
    public async Task Get_ByName_ReturnsMatchingIdentity()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"alice", Default = (global::app.type.item.@bool.@this)false };
        await create.Attach(null, Ctx);
        await create.Start();

        var handler = new Get(Ctx) { Name = (global::app.type.item.text.@this)"alice" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        var identity = (await result.Value()) as Identity;
        await Assert.That(identity!.Name).IsEqualTo("alice");
    }

    [Test]
    public async Task Get_NullName_ReturnsDefaultIdentity()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"mydefault", Default = (global::app.type.item.@bool.@this)true };
        await create.Attach(null, Ctx);
        await create.Start();

        var handler = new Get(Ctx) { Name = null };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        var identity = (await result.Value()) as Identity;
        await Assert.That(identity!.Name).IsEqualTo("mydefault");
        await Assert.That(await FirstName()).IsEqualTo("mydefault");
    }

    [Test]
    public async Task Get_NoIdentitiesExist_AutoCreatesDefault()
    {
        var handler = new Get(Ctx) { Name = null };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        var identity = (await result.Value()) as Identity;
        await Assert.That(identity!.Name).IsEqualTo("default");
        await Assert.That(await FirstName()).IsEqualTo("default");
        await Assert.That(identity.PublicKey).IsNotNull();
    }

    [Test]
    public async Task Get_ReturnsIdentityData_WithAllProperties()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"full", Default = (global::app.type.item.@bool.@this)true };
        await create.Attach(null, Ctx);
        await create.Start();

        var handler = new Get(Ctx) { Name = (global::app.type.item.text.@this)"full" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        var identity = (await result.Value()) as Identity;

        await Assert.That(identity!.Name).IsEqualTo("full");
        await Assert.That(identity.PublicKey).IsNotNull();
        await Assert.That(identity.Secret).IsNotNull();
        await Assert.That(await FirstName()).IsEqualTo("full");
        await Assert.That(await IsArchived("full")).IsFalse();
        await Assert.That(identity.Created).IsNotNull();
    }

    // --- getAll ---

    [Test]
    public async Task GetAll_ReturnsOnlyNonArchived()
    {
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"active1", Default = (global::app.type.item.@bool.@this)false };
        await h1.Attach(null, Ctx);
        await h1.Start();
        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"active2", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, Ctx);
        await h2.Start();
        var h3 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"archived", Default = (global::app.type.item.@bool.@this)false };
        await h3.Attach(null, Ctx);
        await h3.Start();

        var archiveH = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"archived" };
        await archiveH.Attach(null, Ctx);
        await archiveH.Start();

        var handler = new list(Ctx);
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        // the two in use, the first of them the default
        var list = result.GetValue<List<Identity>>();
        await Assert.That(list!.Count).IsEqualTo(2);
        await Assert.That(list.Any(i => i.Name == "archived")).IsFalse();
    }

    [Test]
    public async Task GetAll_AllArchived_ReturnsOnlyTheDefault()
    {
        await Main();
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"only", Default = (global::app.type.item.@bool.@this)false };
        await h1.Attach(null, Ctx);
        await h1.Start();

        var archiveH = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"only" };
        await archiveH.Attach(null, Ctx);
        await archiveH.Start();

        var handler = new list(Ctx);
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        // only the default, which is never archived but by force
        var list = result.GetValue<List<Identity>>();
        await Assert.That(list!.Select(i => i.Name)).IsEquivalentTo(new[] { "main" });
    }

    // --- archive ---

    [Test]
    public async Task Archive_NonDefaultIdentity_MovesItToTheArchived()
    {
        await Main();
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"toarchive", Default = (global::app.type.item.@bool.@this)false };
        await create.Attach(null, Ctx);
        await create.Start();

        var handler = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"toarchive" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        await Assert.That(await IsArchived("toarchive")).IsTrue();
    }

    [Test]
    public async Task Archive_DefaultIdentity_ReturnsError()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"def", Default = (global::app.type.item.@bool.@this)true };
        await create.Attach(null, Ctx);
        await create.Start();

        var handler = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"def" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsFailure();
        await Refused(result, "CannotArchiveDefault");
    }

    [Test]
    public async Task Archive_NonExistentName_ReturnsError()
    {
        var handler = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"nope" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsFailure();
        await Refused(result, "NotFound");
    }

    [Test]
    public async Task Archive_AlreadyArchived_IsIdempotent()
    {
        await Main();
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"twice", Default = (global::app.type.item.@bool.@this)false };
        await create.Attach(null, Ctx);
        await create.Start();

        var h1 = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"twice" };
        await h1.Attach(null, Ctx);
        await h1.Start();

        var h2 = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"twice" };
        await h2.Attach(null, Ctx);
        var result = await h2.Start();
        await Succeeded(result);
    }

    // --- setDefault ---

    [Test]
    public async Task SetDefault_SwitchesDefault_ClearsOldDefault()
    {
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"old", Default = (global::app.type.item.@bool.@this)true };
        await h1.Attach(null, Ctx);
        await h1.Start();
        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"new", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, Ctx);
        await h2.Start();

        var handler = new SetDefault(Ctx) { Name = (global::app.type.item.text.@this)"new" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        await Assert.That(await FirstName()).IsEqualTo("new");
        await Assert.That(await IsArchived("old")).IsFalse();
    }

    [Test]
    public async Task SetDefault_ArchivedOrMissing_ReturnsError()
    {
        // Missing
        var h1 = new SetDefault(Ctx) { Name = (global::app.type.item.text.@this)"missing" };
        await h1.Attach(null, Ctx);
        var r1 = await h1.Start();
        await r1.IsFailure();
        await Refused(r1, "NotFound");

        // Archived
        await Main();
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"arch", Default = (global::app.type.item.@bool.@this)false };
        await create.Attach(null, Ctx);
        await create.Start();
        var archive = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"arch" };
        await archive.Attach(null, Ctx);
        await archive.Start();

        var h2 = new SetDefault(Ctx) { Name = (global::app.type.item.text.@this)"arch" };
        await h2.Attach(null, Ctx);
        var r2 = await h2.Start();
        await r2.IsFailure();
        await Refused(r2, "ArchivedIdentity");
    }

    [Test]
    public async Task SetDefault_AlreadyDefault_IsIdempotent()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"already", Default = (global::app.type.item.@bool.@this)true };
        await create.Attach(null, Ctx);
        await create.Start();

        var handler = new SetDefault(Ctx) { Name = (global::app.type.item.text.@this)"already" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        await Assert.That(await FirstName()).IsEqualTo("already");
    }

    // --- unarchive ---

    [Test]
    public async Task Unarchive_RestoresArchivedIdentity()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"restore", Default = (global::app.type.item.@bool.@this)false };
        await create.Attach(null, Ctx);
        await create.Start();

        var archiveH = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"restore" };
        await archiveH.Attach(null, Ctx);
        await archiveH.Start();

        var handler = new Unarchive(Ctx) { Name = (global::app.type.item.text.@this)"restore" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        var __ia6 = new Get(Ctx) { Name = (global::app.type.item.text.@this)"restore" };
        await __ia6.Attach(null, Ctx);
        var loadResult = await __ia6.Start();
        await Succeeded(loadResult);
        await Assert.That(await IsArchived("restore")).IsFalse();
    }

    [Test]
    public async Task Unarchive_NonExistentName_ReturnsError()
    {
        var handler = new Unarchive(Ctx) { Name = (global::app.type.item.text.@this)"nope" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsFailure();
        await Refused(result, "NotFound");
    }

    [Test]
    public async Task Unarchive_NotArchived_IsIdempotent()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"active", Default = (global::app.type.item.@bool.@this)false };
        await create.Attach(null, Ctx);
        await create.Start();

        var handler = new Unarchive(Ctx) { Name = (global::app.type.item.text.@this)"active" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        var identity = (await result.Value()) as Identity;
        await Assert.That(identity!.Name).IsEqualTo("active");
    }

    // --- rename ---

    [Test]
    public async Task Rename_ChangesName_KeepsKeys()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"oldname", Default = (global::app.type.item.@bool.@this)false };
        await create.Attach(null, Ctx);
        var createResult = await create.Start();
        var originalKey = ((await createResult.Value()) as Identity)!.PublicKey;

        var handler = new Rename(Ctx) { Name = (global::app.type.item.text.@this)"oldname", NewName = (global::app.type.item.text.@this)"newname" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await Succeeded(result);

        var renamed = (await result.Value()) as Identity;
        await Assert.That(renamed!.Name).IsEqualTo("newname");
        await Assert.That(renamed.PublicKey).IsEqualTo(originalKey);

        // Old name should be gone
        var __ia7 = new Get(Ctx) { Name = (global::app.type.item.text.@this)"oldname" };
        await __ia7.Attach(null, Ctx);
        var oldResult = await __ia7.Start();
        await oldResult.IsFailure();
    }

    [Test]
    public async Task Rename_DuplicateNewName_ReturnsError()
    {
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"a", Default = (global::app.type.item.@bool.@this)false };
        await h1.Attach(null, Ctx);
        await Succeeded(await h1.Start());
        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"b", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, Ctx);
        await Succeeded(await h2.Start());

        var handler = new Rename(Ctx) { Name = (global::app.type.item.text.@this)"a", NewName = (global::app.type.item.text.@this)"b" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsFailure();
        await Refused(result, "DuplicateName");
    }

    [Test]
    public async Task Rename_NonExistentName_ReturnsError()
    {
        var handler = new Rename(Ctx) { Name = (global::app.type.item.text.@this)"nope", NewName = (global::app.type.item.text.@this)"whatever" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsFailure();
        await Refused(result, "NotFound");
    }

    [Test]
    public async Task Rename_DefaultIdentity_UpdatesMyIdentity()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"def", Default = (global::app.type.item.@bool.@this)true };
        await create.Attach(null, Ctx);
        await create.Start();

        var handler = new Rename(Ctx) { Name = (global::app.type.item.text.@this)"def", NewName = (global::app.type.item.text.@this)"renamed" };
        await handler.Attach(null, Ctx);
        await handler.Start();

        // %MyIdentity%, the same reference, answers the renamed default
        var myIdentity = (global::app.module.identity.Identity)(await _app.actor.list.System.Identity(Ctx)).Peek()!;
        await Assert.That(myIdentity.Name).IsEqualTo("renamed");
    }

    [Test]
    public async Task Rename_EmptyNewName_ReturnsError()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"valid", Default = (global::app.type.item.@bool.@this)false };
        await create.Attach(null, Ctx);
        await create.Start();

        var handler = new Rename(Ctx) { Name = (global::app.type.item.text.@this)"valid", NewName = (global::app.type.item.text.@this)"" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsFailure();
        await Refused(result, "ValidationError");
    }

    // The private key the app keeps for the identity named — the identity's own, in the identity row; empty when the app
    // holds no identity by that name.
    private async Task<string> StoredKey(string name, PLangEngine? app = null)
    {
        var owner = app ?? _app;
        var context = owner.actor.list.System.Context;
        var setting = await Identities(owner);
        var identity = setting.Identity.Items(context).Concat(setting.Archived.Items(context))
            .Select(row => row.Peek()).OfType<Identity>().FirstOrDefault(each => each.Name == name);
        return identity?.Secret?.ToString() ?? "";
    }

    // --- get by-name does NOT overwrite %MyIdentity% ---

    [Test]
    public async Task Get_ByName_DoesNotOverwriteMyIdentity()
    {
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"main", Default = (global::app.type.item.@bool.@this)true };
        await h1.Attach(null, Ctx);
        await h1.Start();
        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"other", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, Ctx);
        await h2.Start();

        // Fetch non-default by name
        var getOther = new Get(Ctx) { Name = (global::app.type.item.text.@this)"other" };
        await getOther.Attach(null, Ctx);
        await getOther.Start();

        // %MyIdentity% should still be the default, not "other"
        var myIdentity = (global::app.module.identity.Identity)(await _app.actor.list.System.Identity(Ctx)).Peek()!;
        await Assert.That(myIdentity.Name).IsEqualTo("main");
    }

    // --- export refuses until critical actions, and makes no identity to give out ---

    [Test]
    public async Task Export_NullName_OnAnAppHoldingNone_IsRefused_AndMakesNone()
    {
        var handler = new Export(Ctx) { Name = null };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsFailure();
        await Refused(result, "ExportWaitsForCriticalActions");
        await Assert.That(await StoredKey("default")).IsEqualTo("");
    }
}
