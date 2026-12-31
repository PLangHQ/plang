using PLangEngine = global::app.@this;
using Signature = global::app.type.item.signature.@this;

namespace PLang.Tests.App.Modules.signing;

/// <summary>
/// <c>verify</c> on a value that is a signature (<c>%signed!signature%</c>, kept) checks that signature: its signer's end,
/// its hash against the Data under it, its signer's math. The signature of the file it stands in never answers for it.
/// Anna signs the words; Bob is who the app signs as after, so every file saved is his.
/// </summary>
public class KeptSignatureTests
{
    private const string Unsaved = "unsaved", File = "a file", Message = "a message", TheStore = "the store";

    private string _dir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_keptsignature_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_dir);
        _app = global::PLang.Tests.Parent.App(_dir);
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _app.DisposeAsync();
        if (System.IO.Directory.Exists(_dir)) System.IO.Directory.Delete(_dir, true);
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    private async Task<Data> Run(string line) => await (await Ctx.Action(line)).Start(Ctx);

    private async Task Does(params string[] lines)
    {
        foreach (var line in lines)
        {
            var answer = await Run(line);
            await Assert.That(answer.Success).IsTrue().Because($"{line}: {answer.Error?.Key} {answer.Error?.Message}");
        }
    }

    private async Task Set(string name, string action)
    {
        var answer = await Run(action);
        await Assert.That(answer.Success).IsTrue().Because($"{action}: {answer.Error?.Key} {answer.Error?.Message}");
        await Ctx.Variable.Set(name, answer);
    }

    private async Task<string?> Text(string path)
        => (await (await new global::app.type.item.variable.@this(path, _app.type.list).Start(Ctx)).Value())?.ToString();

    // %signed% is `over`, signed by Anna with `more` said; then the app signs as Bob
    private async Task Anna(string more = "", string over = "\"made-up words\"")
    {
        await Set("anna", "identity.create(Name=\"anna\", Default=true)");
        await Set("signed", $"signing.sign(Data={over}{more})");
        await Set("bob", "identity.create(Name=\"bob\", Default=true)");
        await Assert.That(await Text("anna.publickey")).IsNotEqualTo(await Text("bob.publickey"));
        await Assert.That(await Text("signed!signature.identity.publickey")).IsEqualTo(await Text("anna.publickey"));
    }

    // %back% is `signature` as a value, kept in `place` and read back, unread
    private async Task Back(Signature signature, string place)
    {
        var value = new Data("back", signature, context: Ctx);
        await Ctx.Variable.Set("back", value);
        switch (place)
        {
            case File:
                await Does("file.save(Path=\"/back.plang\", Value=%back%)");
                await Set("back", "file.read(Path=\"/back.plang\")");
                break;
            case Message:
                var plang = _app.type.list.Mime("application/plang");
                using (var wire = new System.IO.MemoryStream())
                {
                    await (await plang.Encode(wire, value, Ctx, global::app.View.Out)).IsSuccess();
                    var arrived = await plang.Decode(wire.ToArray(), Ctx, global::app.View.Out, "back");
                    await arrived.IsSuccess();
                    await Ctx.Variable.Set("back", arrived);
                }
                break;
            case TheStore:
                await (await _app.store.Set("kept", "back", value)).IsSuccess();
                await Ctx.Variable.Set("back", await _app.store.Get<global::app.type.item.@this>("kept", "back"));
                break;
        }
    }

    private async Task<Signature> Signed() => (await Ctx.Variable.Get("signed")).Signature!.First;

    private Task<Data> Verify(string more = "") => Run($"signing.verify(Data=%back%{more})");

    // asked before anything has opened it, again, and after an `if`
    private async Task Answers(string? key, string more = "")
    {
        foreach (var when in new[] { "first", "again", "after an if" })
        {
            if (when == "after an if") await Does("condition.if(Left=%back%) { variable.set(Name=%seen%, Value=1) }");
            var verified = await Verify(more);
            await Assert.That(verified.Success).IsEqualTo(key == null).Because($"{when}: {verified.Error?.Key} {verified.Error?.Message}");
            await Assert.That(verified.Error?.Key).IsEqualTo(key).Because(when);
        }
    }

    // the claims of `signature`, over another value or with other bytes
    private Signature Claiming(Signature signature, Data? data = null, global::app.type.item.binary.@this? bytes = null)
        => new(signature.Type, data ?? signature.Data, signature.Algorithm, signature.Nonce, signature.Created, signature.Identity,
            signature.Hash, bytes ?? signature.Signature, signature.Expires, signature.Contract);

    [Test]
    [Arguments(Unsaved)]
    [Arguments(File)]
    [Arguments(Message)]
    [Arguments(TheStore)]
    public async Task ARealOne_Verifies_AndNamesItsOwnSigner(string place)
    {
        await Anna();
        await Back(await Signed(), place);

        await Answers(null);

        await Assert.That(await Text("back.identity.publickey")).IsEqualTo(await Text("anna.publickey"));
    }

    // two signers at once, asked right after the read: Bob's of the file, Anna's of what it holds
    [Test]
    public async Task InAFileJustRead_TheFilesSignerAndItsOwnAreBothNamed()
    {
        await Anna();
        await Back(await Signed(), File);

        await Assert.That(await Text("back!signature.identity.publickey")).IsEqualTo(await Text("bob.publickey"));
        await Assert.That(await Text("back.identity.publickey")).IsEqualTo(await Text("anna.publickey"));
        await Assert.That(await Text("back!signature.identity.publickey")).IsEqualTo(await Text("bob.publickey"));
    }

    [Test]
    [Arguments("variable.set(Name=%over%, Value=\"made-up/notes.txt\", Type=\"path\")")]
    [Arguments("variable.set(Name=%over%, Value=\"is-IS\", Type=\"culture\")")]
    [Arguments("variable.set(Name=%over%, Value={\"total\": 5, \"rows\": [1, 2]})")]
    [Arguments("file.read(Path=\"/dot.png\"); variable.set(Name=%over%, Value=%!data%)")]
    public async Task ARealOne_OverAnyValue_Verifies(string over)
    {
        await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(_dir, "dot.png"), Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="));
        foreach (var line in over.Split("; "))
        {
            var answer = await Run(line);
            await answer.IsSuccess();
            await Ctx.Variable.Set("!data", answer);
        }
        await Anna(over: "%over%");
        await Back(await Signed(), File);

        await Answers(null);
    }

    // Bob's file says yes to nothing but itself
    [Test]
    public async Task OneOverAnotherValue_IsRefused()
    {
        await Anna();
        await Back(Claiming(await Signed(), data: Ctx.Ok("other words")), File);

        await Answers("DataHashMismatch");
    }

    [Test]
    public async Task OneWhoseBytesAreAnothers_IsRefused()
    {
        await Anna();
        await Set("his", "signing.sign(Data=\"made-up words\")");
        await Back(Claiming(await Signed(), bytes: (await Ctx.Variable.Get("his")).Signature!.First.Signature), File);

        await Answers("SignatureInvalid");
    }

    // what claims to be a signature and can't be read as one, signed by Bob: his signature never answers for it
    [Test]
    public async Task OneThatCantBeRead_InWhatBobSigned_AnswersItsOwnError()
    {
        await Set("bob", "identity.create(Name=\"bob\", Default=true)");
        var bob = (global::app.module.identity.Identity)(await (await Ctx.Variable.Get("bob")).Value())!;
        var claim = new Data("back", new global::app.type.item.source("no layer", _app.type.list["signature"]), context: Ctx);
        var signed = await bob.Sign(claim, null, null, null, Ctx);
        await signed.IsSuccess();
        await Ctx.Variable.Set("back", signed);

        var first = await Verify();
        await Assert.That(first.Success).IsFalse();
        await Assert.That(first.Error!.Key).IsNotEqualTo("NoSignature");
        await Assert.That((await Verify()).Error?.Key).IsEqualTo(first.Error.Key);
    }

    // a value that says it is a signature and writes `json` as itself
    private sealed class Claim(global::app.type.@this type, string json) : global::app.type.item.@this(type)
    {
        protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
        {
            using var document = System.Text.Json.JsonDocument.Parse(json, new System.Text.Json.JsonDocumentOptions { MaxDepth = 1000 });
            Put(writer, document.RootElement);
            return default;
        }

        private static void Put(global::app.type.format.IWriter writer, System.Text.Json.JsonElement element)
        {
            switch (element.ValueKind)
            {
                case System.Text.Json.JsonValueKind.Object:
                    writer.BeginObject();
                    foreach (var property in element.EnumerateObject()) { writer.Name(property.Name); Put(writer, property.Value); }
                    writer.EndObject();
                    break;
                case System.Text.Json.JsonValueKind.Array:
                    writer.BeginArray(element.GetArrayLength());
                    foreach (var one in element.EnumerateArray()) Put(writer, one);
                    writer.EndArray();
                    break;
                case System.Text.Json.JsonValueKind.String: writer.String(element.GetString()!); break;
                case System.Text.Json.JsonValueKind.Number: writer.Int(element.GetInt32()); break;
                case System.Text.Json.JsonValueKind.True: writer.Bool(true); break;
                case System.Text.Json.JsonValueKind.False: writer.Bool(false); break;
                default: writer.Null(); break;
            }
        }
    }

    // %back% is a file Bob signed, whose value says it is a signature and is written as `json`
    private async Task BobSigned(string json)
    {
        await Set("bob", "identity.create(Name=\"bob\", Default=true)");
        var bob = (global::app.module.identity.Identity)(await (await Ctx.Variable.Get("bob")).Value())!;
        var claim = new Data("back", new Claim(_app.type.list["signature"], json), context: Ctx);
        var signed = await bob.Sign(claim, null, null, null, Ctx);
        await signed.IsSuccess();
        await Ctx.Variable.Set("signed", signed);
        await Does("file.save(Path=\"/claim.plang\", Value=%signed%)");
        await Set("back", "file.read(Path=\"/claim.plang\")");
    }

    private static string Nested(int levels) => Layer(more: ",\"value\":" + new string('[', levels) + new string(']', levels));

    private static string Layer(string created = "\"2026-01-01T00:00:00+00:00\"", string hash = "keccak256", string more = "")
        => $$"""{"@schema":"signature","type":"ed25519","nonce":"made-up","created":{{created}},"hash":{"type":"{{hash}}","value":""},"signature":""{{more}}}""";

    public static IEnumerable<Func<(string what, string json)>> Unreadable()
    {
        yield return () => ("a hash of no kind", Layer(hash: "made-up"));
        yield return () => ("a text", "\"no layer\"");
        yield return () => ("a number", "5");
        yield return () => ("a list", "[1, 2]");
        yield return () => ("a yes or no", "true");
        yield return () => ("a created that is no date", Layer(created: "\"made-up\""));
        yield return () => ("a created that is a number", Layer(created: "5"));
        yield return () => ("an expires that is no date", Layer(more: ",\"expires\":\"made-up\""));
        yield return () => ("a hash that is no base64", Layer(more: ",\"signature\":\"%%%\""));
        yield return () => ("a hash of no kind, nested deep", Nested(55).Replace("keccak256", "made-up"));
    }

    // deeper than plang's readers read, plang signs nothing: no file of Bob's holds it
    [Test]
    public async Task OneNestedTooDeep_IsNeverSigned()
    {
        var bob = (global::app.module.identity.Identity)(await (await Run("identity.create(Name=\"bob\", Default=true)")).Value())!;
        var claim = new Data("back", new Claim(_app.type.list["signature"], Nested(200)), context: Ctx);

        var signed = await bob.Sign(claim, null, null, null, Ctx);

        await Assert.That(signed.Error?.Key).IsEqualTo("ValueTooDeep");
    }

    [Test]
    [MethodDataSource(nameof(Unreadable))]
    public async Task OneBobSigned_ThatCantBeRead_NeverAnswersYesByHisSignature(string what, string json)
    {
        await BobSigned(json);

        string? key = null;
        foreach (var when in new[] { "first", "again", "after an if" })
        {
            // the if may stop on what can't be read; only that it has asked for the value matters
            if (when == "after an if") await Run("condition.if(Left=%back%) { variable.set(Name=%seen%, Value=1) }");
            var verified = await Verify();
            await Assert.That(verified.Success).IsFalse().Because($"{what}, {when}");
            // the value's own error: what reading it as a signature says, not what the file's signature says
            await Assert.That(new[] { "CreateItemDeclined", "SignatureInvalid", "SignatureMalformed", "MaterializeFailed" })
                .Contains(verified.Error!.Key).Because($"{what}, {when}: {verified.Error.Message}");
            key ??= verified.Error.Key;
            await Assert.That(verified.Error.Key).IsEqualTo(key).Because($"{what}, {when}");
        }
    }

    // what stays as it is: Bob did sign that empty value, so it verifies, and it names no signer
    [Test]
    public async Task AnEmptyOneBobSigned_Verifies_AndNamesNoSigner()
    {
        await BobSigned("null");

        await Answers(null);

        var identity = await (await new global::app.type.item.variable.@this("back.identity", _app.type.list).Start(Ctx)).Value();
        await Assert.That(identity == null || identity.IsNull).IsTrue().Because($"it names no signer: {identity}");
    }

    // a failed result signed with its error is verified as what was signed
    [Test]
    public async Task AFailedResult_ThatWasSigned_Verifies()
    {
        var bob = (global::app.module.identity.Identity)(await (await Run("identity.create(Name=\"bob\", Default=true)")).Value())!;
        var signed = await bob.Sign(Ctx.Error(new global::app.error.@this("made up", "MadeUp", 400)), null, null, null, Ctx);
        await Assert.That(signed.Signature).IsNotNull();
        await Ctx.Variable.Set("back", signed);

        await (await Verify()).IsSuccess();
        await (await Verify()).IsSuccess();
    }

    [Test]
    [Arguments(Unsaved)]
    [Arguments(File)]
    public async Task OnePastItsSignersEnd_IsExpired(string place)
    {
        await Anna(", Expires=\"PT5M\"");
        await Back((await Ctx.Variable.Get("signed")).Earlier(TimeSpan.FromMinutes(6)).Signature!.First, place);

        await Answers("Expired");
    }

    // a message's window is the arrival's: a signature its signer gave no end has none
    [Test]
    [Arguments(File)]
    [Arguments(Message)]
    public async Task AnOldOne_ItsSignerGaveNoEnd_Verifies(string place)
    {
        await Anna();
        await Back((await Ctx.Variable.Get("signed")).Earlier(TimeSpan.FromDays(40)).Signature!.First, place);

        await Answers(null);
    }

    [Test]
    public async Task TheContractsAskedFor_AreTheKeptOnes_NeverTheFiles()
    {
        await Anna(", Contract=[\"Transfer\"]");
        await Set("file", "signing.sign(Data=%signed!signature%, Contract=[\"Files\"])");
        await Does("file.save(Path=\"/file.plang\", Value=%file%)");
        await Set("back", "file.read(Path=\"/file.plang\")");

        await Answers(null, ", Contract=[\"Transfer\"]");
        await Answers("ContractMismatch", ", Contract=[\"Files\"]");
        await Answers("ContractMismatch");
    }

    // the nonce is the arrival's: asked of a kept one, the signed value it came from still arrives, once
    [Test]
    public async Task Asked_ItTakesNoNonce()
    {
        await Anna();
        await Does("file.save(Path=\"/signed.plang\", Value=%signed%)");
        await Back(await Signed(), File);

        await Answers(null);

        await Does("file.read(Path=\"/signed.plang\")");
        await Assert.That((await Run("file.read(Path=\"/signed.plang\")")).Error?.Key).IsEqualTo("NonceReplay");
        await Assert.That((await Run("file.read(Path=\"/back.plang\")")).Error?.Key).IsEqualTo("NonceReplay");
        await Answers(null);
    }
}
