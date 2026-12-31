using app.actor.context;
using app.error;
using app.type.item.variable;
using app.module.code;
using app.module.signing.code;
using app.module.crypto;
using app.module.identity;
using app.module.signing;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.signing;

/// <summary>
/// Tests the verify action handler.
/// Verify checks in order: NoSignature → Expired → ContractMismatch → DataHashMismatch → SignatureInvalid → NonceReplay (a live read only)
/// </summary>
public class VerifyActionTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_verify_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir);
        (_app).TestIdentity();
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

    private async Task<Data> SignHelper(object data, List<string>? contracts = null,
        TimeSpan? expires = null, Dictionary<string, object>? headers = null)
    {
        var action = new sign(Ctx) { Data = new Data("", data, context: Ctx),
            Contract = contracts is null ? null : new global::app.data.@this<global::app.type.item.list.@this>("", global::PLang.Tests.Shared.Make.List(contracts, Ctx), context: Ctx),
            Expires =expires.HasValue ? Ctx.Ok<global::app.type.item.duration.@this>((global::app.type.item.duration.@this)expires.Value) : null,
        };
        return await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);
    }

    private async Task<Data> VerifyHelper(Data signedData, List<string>? contracts = null,
        Dictionary<string, object>? headers = null)
    {
        var action = new verify(Ctx) { Data = signedData,
            Contract = contracts is null ? null : new global::app.data.@this<global::app.type.item.list.@this>("", global::PLang.Tests.Shared.Make.List(contracts, Ctx), context: Ctx),
        };
        return await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);
    }

    // A signature's contracts cross as bare strings, in their slot of the layer: ["C0"], never Data records. The
    // step's signature lies under the send's, which has none of its own.
    [Test]
    public async Task ASignaturesContracts_CrossAsBareStrings()
    {
        var signed = await SignHelper("hello", ["C0"]);
        await signed.IsSuccess();
        using var stream = new System.IO.MemoryStream();
        await (await _app.type.list.Mime("application/plang").Encode(stream, signed, Ctx, global::app.View.Out)).IsSuccess();
        var wire = System.Text.Json.Nodes.JsonNode.Parse(stream.ToArray())!;
        await Assert.That(wire["contract"]).IsNull();
        await Assert.That(wire["value"]!["contract"]!.ToJsonString()).IsEqualTo("[\"C0\"]");
    }

    // sign answers the Data it signed, holding its layer (immutable). To
    // "tamper", rebuild the layer with one field changed but the ORIGINAL
    // signature bytes — verify then fails because the sig no longer covers the
    // changed metadata (or the changed field trips its own check first).
    private static global::app.type.item.signature.@this Layer(Data signed)
        => signed.Signature!.First;

    private static Data Tampered(Data signed,
        global::app.type.item.text.@this? algorithm = null,
        global::app.type.item.datetime.@this? created = null,
        global::app.module.crypto.type.hash.@this? hash = null,
        global::app.type.item.binary.@this? signature = null,
        bool contractsNull = false,
        TimeSpan? window = null,
        bool byItself = false)
    {
        var l = Layer(signed);
        // arrived as a read does: from plang's own store, or — given a window — from another actor, good for the signing
        // setting's window
        if (window is { } w) signed.Context.Setting.Set("app.module.signing.setting.expiry", signed.Context.Ok(signed.Context.Duration(w)));
        var rebuilt = new global::app.type.item.signature.@this(
            l.Type, l.Data, algorithm ?? l.Algorithm, l.Nonce, created ?? l.Created,
            l.Identity, hash ?? l.Hash, signature ?? l.Signature, l.Expires,
            contractsNull ? null : l.Contract,
            new global::app.type.item.signature.@this.Arrival(window is null ? global::app.View.Store : global::app.View.Out, null),
            // byItself: over the Data as it is now, for a test that changes the Data under a signature
            record: byItself ? null : global::PLang.Tests.Shared.SignatureExtensions.Recorded(signed));
        return global::PLang.Tests.Shared.SignatureExtensions.Holding(signed, rebuilt);
    }

    // The tampered layer as it arrives: written out in plang and read back through plang's Decode, the door that checks
    // the signature its read set — from plang's own store, or, given a window, from another actor.
    private async Task<Data> Arrived(Data signed,
        global::app.type.item.text.@this? algorithm = null,
        global::app.type.item.datetime.@this? created = null,
        global::app.module.crypto.type.hash.@this? hash = null,
        global::app.type.item.binary.@this? signature = null,
        bool contractsNull = false,
        TimeSpan? window = null,
        bool byItself = false)
    {
        var held = Tampered(signed, algorithm, created, hash, signature, contractsNull, window, byItself);
        var view = window is null ? global::app.View.Store : global::app.View.Out;
        return await _app.type.list.Mime("application/plang").Decode(await held.AsSigned(view), Ctx, view);
    }

    // The signature as it arrives from another actor: good for the signing setting's window.
    private static Data Live(Data signed, TimeSpan? window = null, global::app.type.item.datetime.@this? created = null)
        => Tampered(signed, created: created, window: window ?? TimeSpan.FromMinutes(5));

    #region Happy Path

    [Test]
    public async Task Verify_ValidSignature_ReturnsSuccess()
    {
        var signed = await SignHelper("hello", contracts: new List<string> { "C0" });
        var result = await VerifyHelper(signed, contracts: new List<string> { "C0" });

        await result.IsSuccess();
    }

    #endregion

    // Through variables, as a program writes it: `sign %data%, write to %signed%`, then `verify %signed%`. The action's
    // Data is the property as written — a reference — so each must read what it names.
    private async Task<Data> Program(string module, string action, params (string, object?)[] properties)
        => await global::PLang.Tests.Shared.Make.Action(Ctx, module, action, properties).Start(Ctx);

    [Test]
    public async Task ASignatureKeptInAVariable_Verifies()
    {
        await Ctx.Variable.Set("data", "hello");
        var signed = await Program("signing", "sign", ("Data", "%data%"));
        await signed.IsSuccess();
        await Ctx.Variable.Set("signed", signed);

        var verified = await Program("signing", "verify", ("Data", "%signed%"));

        await verified.IsSuccess();
        await Assert.That((await verified.Value())?.ToString()).IsEqualTo("true");
    }

    // A signature binds the value it signed: the variable it was signed from changing afterwards changes nothing it holds.
    [Test]
    public async Task ASignature_HoldsTheValueItSigned_NotTheVariable()
    {
        await Ctx.Variable.Set("data", "hello");
        var signed = await Program("signing", "sign", ("Data", "%data%"));
        await signed.IsSuccess();

        await Ctx.Variable.Set("data", "changed");

        await Assert.That((await signed.Value())?.ToString()).IsEqualTo("hello");
        await Ctx.Variable.Set("signed", signed);
        await (await Program("signing", "verify", ("Data", "%signed%"))).IsSuccess();
    }

    // The test suites' fake signer reads its Data as the real one does: a value with no signature is refused, and a
    // signature kept in a variable verifies — so a reference read without what it names can't hide behind it.
    [Test]
    public async Task TheTestSigner_ReadsItsData()
    {
        await using var app = global::PLang.Tests.Parent.App(_tempDir).Testing();
        var ctx = app.actor.list.System.Context;
        await ctx.Variable.Set("plain", "hello");
        var refused = await global::PLang.Tests.Shared.Make.Action(ctx, "signing", "verify", ("Data", "%plain%")).Start(ctx);
        await Assert.That(refused.Error?.Key).IsEqualTo("NoSignature");

        await ctx.Variable.Set("data", "hello");
        await ctx.Variable.Set("signed", await global::PLang.Tests.Shared.Make.Action(ctx, "signing", "sign", ("Data", "%data%")).Start(ctx));
        await (await global::PLang.Tests.Shared.Make.Action(ctx, "signing", "verify", ("Data", "%signed%")).Start(ctx)).IsSuccess();
    }

    #region A signed value is the Data it signed

    // Reads %path% as a program does.
    private async Task<Data> Read(string path)
        => await new global::app.type.item.variable.@this(path, _app.type.list).Start(Ctx);

    private async Task<Data> SignedOrder()
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L, ["message"] = "signed" });
        var signed = await Program("signing", "sign", ("Data", "%order%"));
        await signed.IsSuccess();
        await Ctx.Variable.Set("signed", signed);
        return signed;
    }

    // The identity the app signs as, holding its private key.
    private async Task<global::app.module.identity.Identity> Signer()
        => (global::app.module.identity.Identity)(await _app.actor.list.System.Identity(Ctx)).Peek();

    // %signed!signature.identity% is who signed: the Identity itself, the one that signed.
    [Test]
    public async Task TheSignersIdentity_IsTheIdentityThatSigned()
    {
        var signed = await SignedOrder();
        var signer = await Signer();

        // the signer whole, as it was handed: its key and its private key
        await Assert.That(signed.Signature!.First.Identity.Equals(signer)).IsTrue();
        await Assert.That(signed.Signature.First.Identity.Secret?.Characters).IsEqualTo(signer.Secret!.Characters);
        var identity = await Read("signed!signature.identity");
        await identity.IsSuccess();
        await Assert.That(await identity.Value()).IsTypeOf<global::app.module.identity.Identity>();
        await Assert.That(((global::app.module.identity.Identity)(await identity.Value())!).Equals(signer)).IsTrue();
    }

    // A signature points at its signer by its public key: in every view it writes the key, never the identity whole,
    // so no view of it carries a private key.
    [Test]
    [Arguments("out")]
    [Arguments("store")]
    [Arguments("debug")]
    public async Task ASignature_WritesItsSignerByPublicKey_NeverAPrivateKey(string name)
    {
        var view = name switch { "out" => global::app.View.Out, "store" => global::app.View.Store, _ => global::app.View.Debug };
        var signed = await SignedOrder();
        var signer = await Signer();
        await Assert.That(signer.Secret).IsNotNull();

        using var stream = new System.IO.MemoryStream();
        await (await _app.type.list.Mime("application/plang").Encode(stream, signed, Ctx, view)).IsSuccess();
        var written = System.Text.Encoding.UTF8.GetString(stream.ToArray());

        await Assert.That(System.Text.Json.Nodes.JsonNode.Parse(written)!["identity"]!.GetValue<string>()).IsEqualTo(signer.PublicKey);
        await Assert.That(written).DoesNotContain(signer.Secret!.Characters);
    }

    // A value signed here and read back verifies, and its signer is the one that signed, by key: someone else's form of
    // it, holding no private key.
    [Test]
    public async Task ASignedValue_ReadBack_VerifiesAndIsItsSigner()
    {
        var signed = await SignedOrder();
        var signer = await Signer();
        var plang = _app.type.list.Mime("application/plang");
        using var wire = new System.IO.MemoryStream();
        await (await plang.Encode(wire, signed, Ctx, global::app.View.Out)).IsSuccess();

        var arrived = await plang.Decode(wire.ToArray(), Ctx, global::app.View.Out);
        await arrived.IsSuccess();
        var identity = arrived.Signature!.First.Identity;
        await Assert.That(identity).IsNotSameReferenceAs(signer);
        await Assert.That(identity.Equals(signer)).IsTrue();
        await Assert.That(await identity.Compare(signer, Ctx)).IsEqualTo(global::app.data.Comparison.Equal);
        await Assert.That(identity.Secret).IsNull();
    }

    // `%signed!signature.identity% is <a public key as text>` compares by key.
    [Test]
    public async Task TheSignersIdentity_IsATextPublicKey_ComparedByKey()
    {
        await SignedOrder();
        var signer = await Signer();
        var identity = await Read("signed!signature.identity");

        await Assert.That(await identity.Compare(Ctx.Ok(Ctx.Text(signer.PublicKey)))).IsEqualTo(global::app.data.Comparison.Equal);
        await Assert.That(await identity.Compare(Ctx.Ok(Ctx.Text(signer.PublicKey + "x")))).IsNotEqualTo(global::app.data.Comparison.Equal);
    }

    // In memory as off the wire: %signed.total% is the signed order's total, and %signed!signature% its layer.
    [Test]
    public async Task ASignedValue_ReadsAsTheDataItSigned()
    {
        await SignedOrder();

        await Assert.That((await (await Read("signed.total")).Value())?.ToString()).IsEqualTo("5");
        await Assert.That(await (await Read("signed!signature")).Value()).IsTypeOf<global::app.type.item.signature.@this>();
    }

    // %x!signature.identity% names the signer only of content it signed: a member written after signing drops the
    // signature, so no signer is named.
    [Test]
    public async Task TheSignersIdentity_OfADataChangedAfterSigning_IsEmpty()
    {
        await SignedOrder();
        await new global::app.type.item.variable.@this("signed.message", _app.type.list).Set("changed", Ctx);

        var identity = await Read("signed!signature.identity");
        await identity.IsSuccess();
        await Assert.That((await identity.Value()).IsNull).IsTrue();
    }

    // changed after signing, the Data holds no signature: every member read off it is empty
    [Test]
    [Arguments("identity")]
    [Arguments("created")]
    [Arguments("contracts")]
    [Arguments("nonce")]
    [Arguments("expires")]
    [Arguments("expired")]
    [Arguments("hash")]
    [Arguments("origin")]
    public async Task ASignaturesMember_OfADataChangedAfterSigning_IsEmpty(string member)
    {
        await SignedOrder();
        await new global::app.type.item.variable.@this("signed.message", _app.type.list).Set("changed", Ctx);

        var read = await Read($"signed!signature.{member}");
        await read.IsSuccess();
        await Assert.That((await read.Value()).IsNull).IsTrue();
    }

    // the signature read whole says what its members say: changed after signing, it is empty too — no second door to who
    // signed
    [Test]
    public async Task TheSignatureReadWhole_OfADataChangedAfterSigning_IsEmpty()
    {
        await SignedOrder();
        await new global::app.type.item.variable.@this("signed.message", _app.type.list).Set("changed", Ctx);

        var read = await Read("signed!signature");
        await Assert.That((await read.Value()).IsNull).IsTrue();
    }

    [Test]
    public async Task TheSignersIdentity_OfAnUntouchedSignedData_IsItsName()
    {
        await SignedOrder();
        var identity = await Read("signed!signature.identity");
        await identity.IsSuccess();
        await Assert.That((await identity.Value())?.ToString()).IsEqualTo((await Signer()).PublicKey);
    }

    // A member written after signing drops the signature: the Data names no signer for content it never signed.
    [Test]
    public async Task AMemberWrittenAfterSigning_DropsTheSignature()
    {
        await SignedOrder();
        await new global::app.type.item.variable.@this("signed.message", _app.type.list).Set("changed", Ctx);

        var result = await Program("signing", "verify", ("Data", "%signed%"));
        await Assert.That(result.Error?.Key).IsEqualTo("NoSignature");
    }

    // A signature covers what is on the value, so a property put on it after signing drops it.
    [Test]
    public async Task APropertyAddedAfterSigning_DropsTheSignature()
    {
        await SignedOrder();
        await (await new global::app.type.item.variable.parser.@this("%signed.note%", _app.type.list).Whole!.Set(Ctx.Ok("added"), Ctx)).IsSuccess();

        var result = await Program("signing", "verify", ("Data", "%signed%"));
        await Assert.That(result.Error?.Key).IsEqualTo("NoSignature");
    }

    // What is about the value is under no signature: writing it leaves the signature as it was.
    [Test]
    public async Task WritingWhatIsAboutASignedValue_LeavesTheSignature()
    {
        await SignedOrder();
        await new global::app.type.item.variable.@this("signed!note", _app.type.list).Set("added", Ctx);

        var result = await Program("signing", "verify", ("Data", "%signed%"));
        await Assert.That(result.Error?.Key).IsNull();
    }

    // A Data pointed at a new value drops its signature itself: no write path tells it.
    [Test]
    public async Task ARepointedData_DropsItsSignatureItself()
    {
        await SignedOrder();
        var signed = await Ctx.Variable.Get("signed");
        await Assert.That(signed.Signature).IsNotNull();

        signed.SetValue(new Dictionary<string, object?> { ["message"] = "repointed" });

        await Assert.That(signed.Signature).IsNull();
    }

    // A signed value kept in a list is the same signed Data: its row verifies.
    [Test]
    public async Task ASignedValue_InAList_Verifies()
    {
        await SignedOrder();
        await Ctx.Variable.Set("list", new List<object?>());
        await (await global::PLang.Tests.Shared.Make.Action(Ctx, "list", "add", ("Value", "%signed%"),
            global::PLang.Tests.Shared.Make.Param(Ctx, "ListName", "%list%", "variable")).Start(Ctx)).IsSuccess();

        await (await Program("signing", "verify", ("Data", "%list[0]%"))).IsSuccess();
    }

    // A property a value carries (`set %order!note% = …`) stays on it in a list.
    [Test]
    public async Task AProperty_SurvivesTheAdd()
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        await new global::app.type.item.variable.@this("order!note", _app.type.list).Set("kept", Ctx);
        await Ctx.Variable.Set("orders", new List<object?>());
        await (await global::PLang.Tests.Shared.Make.Action(Ctx, "list", "add", ("Value", "%order%"),
            global::PLang.Tests.Shared.Make.Param(Ctx, "ListName", "%orders%", "variable")).Start(Ctx)).IsSuccess();

        await Assert.That((await (await Read("orders[0]!note")).Value())?.ToString()).IsEqualTo("kept");
    }

    // A member kept beside a value it has no place in (`set %name.lang% = "is"` on a text) stays with it in a list.
    [Test]
    public async Task AKeptMember_SurvivesTheAdd()
    {
        await Ctx.Variable.Set("name", "Ada");
        await new global::app.type.item.variable.@this("name.lang", _app.type.list).Set("is", Ctx);
        await Ctx.Variable.Set("names", new List<object?>());
        await (await global::PLang.Tests.Shared.Make.Action(Ctx, "list", "add", ("Value", "%name%"),
            global::PLang.Tests.Shared.Make.Param(Ctx, "ListName", "%names%", "variable")).Start(Ctx)).IsSuccess();

        await Assert.That((await (await Read("names[0].lang")).Value())?.ToString()).IsEqualTo("is");
    }

    // In memory a row keeps its signature; across actors a list rides in ONE signature that attests the whole, and its
    // rows arrive as values — a row read off the wire has no signature of its own, the list's verify is what passes.
    [Test]
    public async Task AListAcrossTheWire_IsSignedWhole_ItsRowsAreValues()
    {
        await SignedOrder();
        await Ctx.Variable.Set("orders", new List<object?>());
        await (await global::PLang.Tests.Shared.Make.Action(Ctx, "list", "add", ("Value", "%signed%"),
            global::PLang.Tests.Shared.Make.Param(Ctx, "ListName", "%orders%", "variable")).Start(Ctx)).IsSuccess();
        var plang = _app.type.list.Mime("application/plang");
        using var wire = new System.IO.MemoryStream();
        await (await plang.Encode(wire, await Read("orders"), Ctx, global::app.View.Out)).IsSuccess();

        var arrived = await plang.Decode(wire.ToArray(), Ctx, global::app.View.Out);
        await arrived.IsSuccess();
        await Ctx.Variable.Set("arrived", arrived);

        await Assert.That((await Program("signing", "verify", ("Data", "%arrived[0]%"))).Error?.Key).IsEqualTo("NoSignature");
    }

    // A changed value holds no signature, so the app that sends it signs it afresh: it arrives good, its sender's.
    [Test]
    public async Task AChangedSignedValue_IsSignedAfreshByItsSender()
    {
        await SignedOrder();
        await new global::app.type.item.variable.@this("signed.message", _app.type.list).Set("changed", Ctx);
        var plang = _app.type.list.Mime("application/plang");
        using var wire = new System.IO.MemoryStream();
        await (await plang.Encode(wire, await Read("signed"), Ctx, global::app.View.Out)).IsSuccess();

        var arrived = await plang.Decode(wire.ToArray(), Ctx, global::app.View.Out);

        await arrived.IsSuccess();
        await Ctx.Variable.Set("arrived", arrived);
        await Assert.That((await (await Read("arrived.message")).Value())?.ToString()).IsEqualTo("changed");
        await Assert.That((await (await Read("arrived!signature.identity")).Value())?.ToString()).IsEqualTo((await Signer()).PublicKey);
    }

    // A signature binds the content, not the name it is bound under: one kept in plang's own store, read back and bound
    // as another variable, still verifies.
    [Test]
    public async Task AStoredSignedValue_BoundUnderAnotherName_Verifies()
    {
        // the store's write signs it, in the store's view
        var value = new Data("row", global::app.type.item.@this.Create(new Dictionary<string, object?> { ["total"] = 5L }, Ctx), context: Ctx);
        var plang = _app.type.list.Mime("application/plang");
        using var store = new System.IO.MemoryStream();
        await (await plang.Encode(store, value, Ctx, global::app.View.Store)).IsSuccess();
        var read = await plang.Decode(store.ToArray(), Ctx, global::app.View.Store);
        await read.IsSuccess();
        await Ctx.Variable.Set("row", read);

        await (await Program("signing", "verify", ("Data", "%row%"))).IsSuccess();
    }

    #endregion

    #region Error Keys

    [Test]
    public async Task Verify_NoSignature_Error()
    {
        var data = Ctx.Ok("unsigned");
        var result = await VerifyHelper(data, contracts: new List<string> { "C0" });

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("NoSignature");
    }

    [Test]
    public async Task Verify_TamperedAlgorithm_Error()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        var result = await Arrived(signed, algorithm: Ctx.Text("unknown-algo"));
        await result.IsFailure();
        // Tampered algorithm changes the signing bytes, so signature verification fails.
        await Assert.That(result.Error!.Key).IsEqualTo("SignatureInvalid");
    }

    [Test]
    public async Task Verify_Expired_Error()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" }, expires: TimeSpan.FromMilliseconds(50));
        await Task.Delay(100);

        var result = await VerifyHelper(signed, contracts: new List<string> { "C0" });
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Expired");
    }

    // A live read past its window has expired, though its signer signed no expiry.
    [Test]
    public async Task Verify_LiveReadPastItsWindow_Expired()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        var live = Live(signed, window: TimeSpan.FromSeconds(1),
            created: new global::app.type.item.datetime.@this(DateTimeOffset.UtcNow.AddHours(-1), _app.type.list[typeof(global::app.type.item.datetime.@this)]));

        var result = await VerifyHelper(live, contracts: new List<string> { "C0" });
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Expired");
    }

    [Test]
    public async Task Verify_NonceReplay_Error()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        var first = await Arrived(signed, window: TimeSpan.FromMinutes(5));
        await first.IsSuccess();

        // The same signature arriving again — a second live read, same nonce → replay.
        var second = await Arrived(signed, window: TimeSpan.FromMinutes(5));
        await second.IsFailure();
        await Assert.That(second.Error!.Key).IsEqualTo("NonceReplay");
    }

    // A signature not read live (from plang's own store) presents the same nonce on every read: not replay.
    [Test]
    public async Task Verify_NotLive_SameNonceAgain_Succeeds()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        await (await VerifyHelper(signed, contracts: new List<string> { "C0" })).IsSuccess();
        await (await VerifyHelper(signed, contracts: new List<string> { "C0" })).IsSuccess();
    }

    // Expires is what the signer signed, never capped, and nothing else: one that arrived from another actor whose signer
    // named none has none, and the arrival's window is what ends it (expired past the window after Created).
    [Test]
    public async Task Expires_IsTheSignersOwn_TheWindowEndsAnArrivalWhoseSignerNamedNone()
    {
        var signedLong = await SignHelper("test", expires: TimeSpan.FromHours(1));
        var liveLong = Live(signedLong, window: TimeSpan.FromMinutes(5));
        await (await VerifyHelper(liveLong)).IsSuccess();
        await Assert.That(Layer(liveLong).Expires!.Value).IsEqualTo(Layer(signedLong).Expires!.Value);

        var unbounded = Live(await SignHelper("test"), window: TimeSpan.FromMinutes(5));
        await (await VerifyHelper(unbounded)).IsSuccess();
        var layer = Layer(unbounded);
        await Assert.That(layer.Expires).IsNull();
        async Task<bool> ExpiredAfter(int minutes)
            => (await Layer(Live(unbounded.Earlier(TimeSpan.FromMinutes(minutes)), window: TimeSpan.FromMinutes(5))).Expired(Ctx)).Value;
        await Assert.That(await ExpiredAfter(4)).IsFalse();
        await Assert.That(await ExpiredAfter(6)).IsTrue();

        await Assert.That(Layer(await SignHelper("test")).Expires).IsNull();
    }

    // when a value was signed, and so when it ends, is the machine's time, whatever the program sets %NowUtc% to
    [Test]
    [Arguments(2000)]
    [Arguments(2100)]
    public async Task ASignaturesTimes_AreTheMachines_WhateverNowUtcIsSetTo(int year)
    {
        await Ctx.SetNowUtc(new DateTimeOffset(year, 1, 1, 0, 0, 0, TimeSpan.Zero));

        var before = DateTimeOffset.UtcNow;
        var signed = await SignHelper("test", expires: TimeSpan.FromHours(1));
        var after = DateTimeOffset.UtcNow;

        await signed.IsSuccess();
        await Assert.That(Layer(signed).Created.Value).IsBetween(before, after);
        await Assert.That(Layer(signed).Expires!.Value).IsEqualTo(Layer(signed).Created.Value + TimeSpan.FromHours(1));
    }

    // %x!signature.expired% asks the signature against the machine's clock, whatever the program sets %NowUtc% to.
    [Test]
    public async Task Expired_IsReadAsAMember()
    {
        var signed = await SignHelper("test");
        var past = Live(signed, window: TimeSpan.FromSeconds(1),
            created: new global::app.type.item.datetime.@this(DateTimeOffset.UtcNow.AddHours(-1), _app.type.list[typeof(global::app.type.item.datetime.@this)]));
        await Ctx.Variable.Set("past", past);
        await Ctx.Variable.Set("live", Live(signed));
        async Task Answers()
        {
            await Assert.That((await (await Read("past!signature.expired")).Value())?.ToString()).IsEqualTo("true");
            await Assert.That((await (await Read("live!signature.expired")).Value())?.ToString()).IsEqualTo("false");
        }

        await Answers();
        await Ctx.SetNowUtc(new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero));
        await Answers();
        await Ctx.SetNowUtc(new DateTimeOffset(2100, 1, 1, 0, 0, 0, TimeSpan.Zero));
        await Answers();
    }

    [Test]
    public async Task Verify_ContractMismatch_Error()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });

        var result = await VerifyHelper(signed, contracts: new List<string> { "C1" });
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ContractMismatch");
    }

    // The digest covers the Data's properties: arrived with one property changed (same value, same signature bytes), it
    // no longer matches its hash.
    [Test]
    public async Task Verify_HeldDataPropertyChanged_DataHashMismatch()
    {
        var data = new Data("", "hello", context: Ctx);
        data.Properties.Set("note", "signed");
        var signed = await new global::app.goal.step.action.composed.@this(new sign(Ctx) { Data = data }, Ctx).Start(Ctx);
        await signed.IsSuccess();
        var l = Layer(signed);
        var changed = new Data("", l.Data.Peek(), context: Ctx);
        changed.Properties.Set("note", "changed");
        changed.Signature = new global::app.type.item.signature.list.@this(l);

        var result = await Arrived(changed, byItself: true);
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    [Test]
    public async Task Verify_DataHashMismatch_Error()
    {
        var signed = await SignHelper(new { amount = 100 }, contracts: new List<string> { "C0" });
        var result = await Arrived(signed,
            hash: new global::app.module.crypto.type.hash.@this(new byte[32], (global::app.module.crypto.type.hash.kind.keccak256.@this)_app.type.list[typeof(global::app.module.crypto.type.hash.@this)].kind["keccak256"]!));
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    [Test]
    public async Task Verify_SignatureInvalid_Error()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        var sigBytes = (byte[])Layer(signed).Signature.Value.Clone();
        sigBytes[0] ^= 0xFF;
        var result = await Arrived(signed, signature: new global::app.type.item.binary.@this(sigBytes, _app.type.list[typeof(global::app.type.item.binary.@this)]));
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("SignatureInvalid");
    }

    #endregion

    #region Contract Matching

    [Test]
    public async Task Verify_ContractMatch_OrderIndependent()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0", "C1" });

        var result = await VerifyHelper(signed, contracts: new List<string> { "C1", "C0" });
        await result.IsSuccess();
    }

    [Test]
    public async Task Verify_NullContracts_BothNull_Succeeds()
    {
        var signed = await SignHelper("test");

        var result = await VerifyHelper(signed, contracts: null);
        await result.IsSuccess();
    }

    [Test]
    public async Task Verify_WithContracts_HappyPath()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0", "C1" });

        var result = await VerifyHelper(signed, contracts: new List<string> { "C0", "C1" });
        await result.IsSuccess();
    }

    [Test]
    public async Task Verify_Algorithm_IsEd25519_AndVerifies()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        await Assert.That(Layer(signed).Algorithm.ToString()).IsEqualTo("ed25519");

        var result = await VerifyHelper(signed, contracts: new List<string> { "C0" });
        await result.IsSuccess();
    }

    #endregion

    #region Nonce Cache Contract

    [Test]
    public async Task Verify_FreshNonce_StoredInCache()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        var nonce = Layer(signed).Nonce.ToString();
        var signer = Layer(signed).Identity.PublicKey;

        var result = await Arrived(signed, window: TimeSpan.FromMinutes(5));
        await result.IsSuccess();

        // a nonce is its signer's
        var cached = await _app.Cache.GetAsync($"nonce:{signer}:{nonce}");
        await Assert.That(cached).IsNotNull();
    }

    #endregion

    #region Boundary Conditions

    [Test]
    public async Task Verify_LiveReadWithinItsWindow_Succeeds()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        var result = await VerifyHelper(Live(signed, window: TimeSpan.FromMinutes(1)), contracts: new List<string> { "C0" });
        await result.IsSuccess();
    }

    #endregion

    #region Empty Contracts

    [Test]
    public async Task Verify_EmptyContractsList_BothEmpty_Succeeds()
    {
        var signed = await SignHelper("test", contracts: new List<string>());
        var result = await VerifyHelper(signed, contracts: new List<string>());

        await result.IsSuccess();
    }

    [Test]
    public async Task Verify_RequiredContracts_SignedHasNone_ReturnsError()
    {
        var signed = await SignHelper("test");
        var result = await VerifyHelper(signed, contracts: new List<string> { "C0" });

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ContractMismatch");
    }

    #endregion

    #region Different Nonce Succeeds

    [Test]
    public async Task Verify_SecondDifferentNonce_Succeeds()
    {
        var signed1 = await SignHelper("hello", contracts: new List<string> { "C0" });
        var signed2 = await SignHelper("world", contracts: new List<string> { "C0" });

        var result1 = await VerifyHelper(signed1, contracts: new List<string> { "C0" });
        var result2 = await VerifyHelper(signed2, contracts: new List<string> { "C0" });

        await result1.IsSuccess();
        await result2.IsSuccess();
    }

    #endregion

    #region Tampered Contracts on Signature

    // the contracts are in the bytes the signer signed: removed in transit, the signature no longer holds, before any
    // contract is asked of it
    [Test]
    public async Task Verify_SignedDataContractsNull_RequiredNotNull_ReturnsError()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        var result = await Arrived(signed, contractsNull: true);
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("SignatureInvalid");
    }

    #endregion

    #region Verify Check Order

    [Test]
    public async Task Verify_ExpiredAndNonceReplay_ReturnsExpiredNotNonceReplay()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" }, expires: TimeSpan.FromMilliseconds(50));
        var first = await VerifyHelper(signed, contracts: new List<string> { "C0" });
        await Task.Delay(100);

        // Expired is checked before NonceReplay.
        var second = await VerifyHelper(signed, contracts: new List<string> { "C0" });
        await second.IsFailure();
        await Assert.That(second.Error!.Key).IsEqualTo("Expired");
    }

    [Test]
    public async Task Verify_LiveExpiredAndContractMismatch_ReturnsExpiredNotContractMismatch()
    {
        var signed = await SignHelper("test", contracts: new List<string> { "C0" });
        var live = Live(signed, window: TimeSpan.FromSeconds(1),
            created: new global::app.type.item.datetime.@this(DateTimeOffset.UtcNow.AddHours(-1), _app.type.list[typeof(global::app.type.item.datetime.@this)]));

        var result = await VerifyHelper(live, contracts: new List<string> { "C1" });
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Expired");
    }

    #endregion

}
