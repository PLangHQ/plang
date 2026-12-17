using System.Text.Json;
using app;
using app.type.format;
using app.error;
using app.module.identity;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Serializers;

// Record with an auto-generated ToString — used to prove AssertionError.Message
// does not fall back to value.ToString() (which would print every field, including
// [Sensitive] ones). This is the exact vector for security finding #3 on the
// junit.xml path where only Error.Message is emitted.
file sealed record LeakySecretRecord(string Name, [property: Sensitive] string Secret);

// Non-string [Sensitive] carrier — proves DiagnosticOutput still renders the key
// with a "******" placeholder instead of silently stripping the property.
file sealed class NonStringSecretCarrier
{
    public string Name { get; set; } = "";
    [Sensitive] public byte[] Key { get; set; } = Array.Empty<byte>();
}

// A plain carrier of a [Sensitive] string beside plain ones — what a raw serializer and a dump see.
file sealed class StringSecretCarrier
{
    [Out, Store] public string Name { get; set; } = "";
    [Out, Store] public string PublicKey { get; set; } = "";
    [Store, Sensitive] public string PrivateKey { get; set; } = "";
}

public class SensitivePropertyFilterTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;
    private global::app.type.kind.@this Json => Ctx.Format("application/json");

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_sensitive_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = new PLangEngine(_tempDir, global::PLang.Tests.Parent.Actor).Consenting();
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

    [Test]
    public async Task Sensitive_ExcludedFromJsonStreamSerializer()
    {
        // a setting whose key is [Out, Sensitive]: the wire writes its endpoint, never the key
        var setting = new global::app.module.llm.decider.setting(_app.type.list[typeof(global::app.module.llm.decider.setting)])
        {
            Key = "secret456",
            Endpoint = "https://endpoint.test/pubkey123",
        };

        var json = (await Json.Serialize(_app.Ok(setting), Ctx).Value())!.Clr<string>()!;

        await Assert.That(json).Contains("pubkey123");
        await Assert.That(json).DoesNotContain("secret456");
    }

    [Test]
    public async Task Sensitive_IncludedInRawJsonSerializer()
    {
        var identity = new StringSecretCarrier { Name = "test", PublicKey = "pubkey123", PrivateKey = "secret456" };

        // Raw JsonSerializer (used by DataSource) has no global::app.type.format.filter.Sensitive
        var json = JsonSerializer.Serialize(identity);

        await Assert.That(json).Contains("pubkey123");
        await Assert.That(json).Contains("secret456");
    }

    [Test]
    public async Task Sensitive_NoOpOnTypesWithoutAttribute()
    {
        // A type without [Sensitive] should serialize normally
        var obj = new { Name = (global::app.type.item.text.@this)"test", Value = 42 };

        var json = (await Json.Serialize(_app.Ok(obj), Ctx).Value())!.Clr<string>()!;

        await Assert.That(json).Contains("test");
        await Assert.That(json).Contains("42");
    }

    // Diagnostic output (the json writer's Debug view) keeps the [Sensitive] key visible and masks the
    // value. Distinguishing absent / null / redacted matters when a human is reading a crash dump — the
    // key must still appear.
    [Test]
    public async Task Sensitive_DiagnosticOutput_MasksValueAsAsterisks()
    {
        var identity = new StringSecretCarrier { Name = "test", PublicKey = "pubkey123", PrivateKey = "secret456" };

        var json = await global::app.type.item.@this.Create(identity, _app.actor.list.User.Context).Debug(_app.actor.list.User.Context);

        await Assert.That(json).Contains("pubkey123");
        await Assert.That(json).DoesNotContain("secret456");
        await Assert.That(json).Contains("privateKey");
        await Assert.That(json).Contains("****");
    }

    // A debug dump of a dict holding a secret-bearing value shows its key, masked.
    [Test]
    public async Task Sensitive_InADebugDumpOfADict_IsMasked()
    {
        var values = new Dictionary<string, object?>
        {
            ["id"] = new StringSecretCarrier { Name = "test", PublicKey = "pubkey123", PrivateKey = "secret456" },
        };

        var json = await global::app.type.item.@this.Create(values, _app.actor.list.User.Context).Debug(_app.actor.list.User.Context);

        await Assert.That(json).DoesNotContain("secret456");
        await Assert.That(json).Contains("privateKey");
        await Assert.That(json).Contains("****");
    }

    // CamelCaseIndented is the storage/output format — it must NOT mask or strip,
    // otherwise .build/app.pr round-trips would lose sensitive data.
    [Test]
    public async Task Sensitive_CamelCaseIndented_KeepsSensitiveData()
    {
        var identity = new StringSecretCarrier { Name = "test", PublicKey = "pubkey123", PrivateKey = "secret456" };

        var json = JsonSerializer.Serialize(identity, global::app.Utils.Json.CamelCaseIndented);

        await Assert.That(json).Contains("secret456");
    }

    // Regression for security finding #3, JUnit path: BuildJUnit emits only
    // run.Error?.Message — so AssertionError.Message itself must be masked,
    // not just the structured expected/actual fields in the JSON envelope.
    // A record's auto-ToString prints every field; the old FormatValue used
    // value.ToString() for non-strings and leaked the raw Secret.
    [Test]
    public async Task AssertionError_Message_MasksSensitiveViaDiagnosticOutput()
    {
        var actual = new LeakySecretRecord("alice", "topsecret-PLAINTEXT-777");
        var ctx = _app.actor.list.User.Context;
        var failed = await new global::app.goal.step.action.composed.@this(new global::app.module.assert.Equals(ctx) { Expected = ctx.Ok("nope"), Actual = ctx.Ok(actual) }, ctx).Start(ctx);
        var error = failed.Error!;

        await Assert.That(error.Message).DoesNotContain("topsecret-PLAINTEXT-777");
        await Assert.That(error.Message).Contains("****");
        // Key name stays visible — distinguishing absent / null / redacted is
        // the contract DiagnosticOutput promises.
        await Assert.That(error.Message).Contains("secret");
    }

    // A non-string [Sensitive] property keeps its key visible in diagnostic output so a human
    // reading a crash dump can distinguish "not set" from "redacted"; the mask renders whatever
    // the source type.
    [Test]
    public async Task Sensitive_NonStringProperty_RendersMaskedValueNotStripped()
    {
        var obj = new NonStringSecretCarrier { Name = "ed25519", Key = new byte[] { 0xDE, 0xAD, 0xBE, 0xEF } };

        var json = await global::app.type.item.@this.Create(obj, _app.actor.list.User.Context).Debug(_app.actor.list.User.Context);

        await Assert.That(json).Contains("key");
        await Assert.That(json).Contains("****");
        // base64 of the bytes, never leaked
        await Assert.That(json).DoesNotContain("3q2+7w==");
        await Assert.That(json).DoesNotContain("3q2-7w");
    }

    [Test]
    public async Task Sensitive_IdentityData_PrivateKeyExcluded()
    {
        // End-to-end: create real identity, serialize, verify its private key (the key row's) absent
        var create = new Create(_app.actor.list.System.Context) { Name = (global::app.type.item.text.@this)"e2e", Default = (global::app.type.item.@bool.@this)true };
        await create.Attach(null, _app.actor.list.System.Context);
        await (await create.Start()).IsSuccess();
        // the identity as its owner holds it, and the private key the app keeps for it in the key row
        Identity? identity = null;
        foreach (var row in (await _app.actor.list.System.Setting.Get<global::app.module.identity.setting.@this>()).Identity.Items(Ctx))
            if ((await row.Value()) is Identity stored && stored.Name == "e2e") identity = stored;
        var privateKey = (await _app.actor.list.System.Setting.Get<global::app.module.identity.key.setting.@this>())
            .Key.Get(identity!.PublicKey, Ctx)?.Peek()?.ToString() ?? "";
        await Assert.That(privateKey).IsNotEmpty();

        var json = (await Json.Serialize(_app.Ok(identity), Ctx).Value())!.Clr<string>()!;

        // Deserialize back to check values — raw Contains() fails when base64 '+' is escaped to '\u002B'
        var deserialized = JsonSerializer.Deserialize<JsonElement>(json);
        await Assert.That(deserialized.GetProperty("publicKey").GetString()).IsEqualTo(identity!.PublicKey);
        await Assert.That(json).DoesNotContain(privateKey);
        // Also check the escaped form of the private key isn't present
        var escapedPrivateKey = JsonSerializer.Serialize(privateKey).Trim('"');
        await Assert.That(json).DoesNotContain(escapedPrivateKey);
        await Assert.That(deserialized.GetProperty("name").GetString()).IsEqualTo("e2e");
    }
}
