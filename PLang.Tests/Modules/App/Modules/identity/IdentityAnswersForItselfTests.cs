using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.identity;

// The identity plan's stage 1: the Identity answers for itself — it compares by its public key, an actor holds who it
// acts for, the app's identity is the identity code's answer (%MyIdentity% points at it and never writes its key), and
// an archived identity is still the app's.
public class IdentityAnswersForItselfTests
{
    private static string Folder()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-identity-" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(root);
        return root;
    }

    private static Identity Holding(global::app.actor.context.@this context, string publicKey, string? privateKey = null)
    {
        var type = context.App.type.list[typeof(Identity)];
        return privateKey == null
            ? new Identity("x", type) { PublicKey = publicKey }
            : new Identity("x", context.Secret(privateKey), type) { PublicKey = publicKey };
    }

    private static async Task<global::app.data.Comparison> Compared(global::app.type.item.@this left, global::app.type.item.@this right,
        global::app.actor.context.@this context) => await left.Compare(right, context);

    // two identities with the same public key are the same identity, with the private key or without; a key differing
    // only in case is another identity
    [Test] public async Task AnIdentity_IsItsPublicKey_Exactly()
    {
        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root).Testing();
            var context = app.actor.list.User.Context;

            await Assert.That(await Compared(Holding(context, "AbCd-_x"), Holding(context, "AbCd-_x", "private"), context))
                .IsEqualTo(global::app.data.Comparison.Equal);
            await Assert.That(await Compared(Holding(context, "AbCd-_x"), Holding(context, "abcd-_x"), context))
                .IsNotEqualTo(global::app.data.Comparison.Equal);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // an identity and a text holding its key are the same, with the text on either side of `is`; a text differing only
    // in case is not (text's own compare is case-blind: the identity drives)
    [Test] public async Task AnIdentityAndAText_CompareByTheKey_WhicheverSideTheTextIs()
    {
        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root).Testing();
            var context = app.actor.list.User.Context;
            var identity = Holding(context, "AbCd-_x");

            await Assert.That(await Compared(identity, context.Text("AbCd-_x"), context)).IsEqualTo(global::app.data.Comparison.Equal);
            await Assert.That(await Compared(context.Text("AbCd-_x"), identity, context)).IsEqualTo(global::app.data.Comparison.Equal);
            await Assert.That(await Compared(identity, context.Text("abcd-_x"), context)).IsNotEqualTo(global::app.data.Comparison.Equal);
            await Assert.That(await Compared(context.Text("abcd-_x"), identity, context)).IsNotEqualTo(global::app.data.Comparison.Equal);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // a User nobody set an identity on has an empty %Identity%, never the app's: `if %Identity% is %MyIdentity%` is false
    [Test] public async Task AUserNobodySet_HasNoIdentity_AndIsNotTheApp()
    {
        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root).Testing();
            var context = app.actor.list.User.Context;

            // as `==` holds each operand: a reference to nothing is null, and null is not the app's identity
            var identity = await (await context.Variable.Get("Identity")).Held();
            var mine = (await (await context.Variable.Get("MyIdentity")).Held())!;
            await Assert.That(identity is null or global::app.type.item.@null.@this).IsTrue();
            if (identity != null)
                await Assert.That(await identity.Compare(mine, context)).IsNotEqualTo(global::app.data.Comparison.Equal);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // in a local start the User acts for nobody: %Identity% is none, so `if %Identity% is %MyIdentity%` is false; and
    // %MyIdentity% read twice is the same identity
    [Test] public async Task ALocalStartsUser_ActsForNone_AndMyIdentityReadTwiceIsTheSame()
    {
        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root).Testing();
            var context = app.actor.list.User.Context;

            var identity = await (await context.Variable.Get("Identity")).Value();
            await Assert.That(identity is null or global::app.type.item.@null.@this).IsTrue();
            // as `==` compares them: the values held, the identity driving
            var mine = (await (await context.Variable.Get("MyIdentity")).Held())!;
            var again = (await (await context.Variable.Get("MyIdentity")).Held())!;
            await Assert.That(await mine.Compare(again, context)).IsEqualTo(global::app.data.Comparison.Equal);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // a step holding %MyIdentity% can't read or write out its private key: written in Out, Snapshot and Debug the
    // identity holds none; only plang's databases (the store view) keep it
    [Test] public async Task TheIdentityThatSigns_WritesNoKey_InAnyView()
    {
        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root);
            var context = app.actor.list.User.Context;
            var mine = await context.Variable.Get("MyIdentity");
            var identity = await app.Identity();
            // the key as the json writer writes it ('+' escaped), so a key with one can't hide from the check
            var key = System.Text.Json.JsonSerializer.Serialize(identity.Secret!.Characters).Trim('"');
            async Task<string> Written(global::app.View view)
            {
                using var stream = new System.IO.MemoryStream();
                await (await app.type.list.Plang.Encode(stream, mine, context, view)).IsSuccess();
                return System.Text.Encoding.UTF8.GetString(stream.ToArray());
            }

            await Assert.That(await mine.Peek()!.Compare(identity, context)).IsEqualTo(global::app.data.Comparison.Equal);
            foreach (var view in new[] { global::app.View.Out, global::app.View.Snapshot, global::app.View.Debug })
            {
                var written = await Written(view);
                await Assert.That(written).Contains(identity.PublicKey);
                await Assert.That(written).DoesNotContain(key);
            }
            await Assert.That(await Written(global::app.View.Store)).Contains(key);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // an identity in text is its public key, never the name its app chose: inside a text, and written out to a text
    // channel. As json it is its name and its key.
    [Test] public async Task AnIdentity_InText_IsItsPublicKey_InJson_ItsNameAndKey()
    {
        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root);
            var context = app.actor.list.User.Context;
            var key = (await app.Identity()).PublicKey;
            async Task<string> Written(global::app.data.@this data, string mime)
            {
                using var stream = new System.IO.MemoryStream();
                await (await app.type.list.Mime(mime).Encode(stream, data, context, global::app.View.Out)).IsSuccess();
                return System.Text.Encoding.UTF8.GetString(stream.ToArray());
            }

            await (await Make.Action(context, "variable", "set", Make.Param(context, "Name", "line", "variable"), ("Value", "I am %MyIdentity%.")).Start(context)).IsSuccess();
            await Assert.That((await context.Variable.GetValue("line"))?.ToString()).IsEqualTo($"I am {key}.");

            var mine = await context.Variable.Get("MyIdentity");
            await Assert.That(await Written(mine, "text/plain")).IsEqualTo(key);
            // in a list too
            var all = await Make.Action(context, "identity", "list").Start(context);
            await Assert.That(await Written(all, "text/plain")).IsEqualTo($"[\"{key}\"]");

            var json = System.Text.Json.Nodes.JsonNode.Parse(await Written(mine, "application/json"))!;
            await Assert.That(json["name"]!.GetValue<string>()).IsEqualTo("default");
            await Assert.That(json["publicKey"]!.GetValue<string>()).IsEqualTo(key);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // nothing is read at the app's start: the first sign asks the identity code, and a first run's identity row is signed
    // by the identity it holds, with its key, so nothing waits on itself
    [Test] public async Task TheFirstSign_MakesTheIdentity_ItsRowSignedByIt()
    {
        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root);
            var system = app.actor.list.System;
            var context = app.actor.list.User.Context;
            await Assert.That((await system.Setting.Get<global::app.module.identity.setting.@this>()).Identity.CountRaw).IsEqualTo(0);

            await context.Variable.Set("x", context.Text("a value"));
            var signed = await (await context.Action("signing.sign(Data=%x%)")).Start(context);
            await signed.IsSuccess();

            var identities = await system.Setting.Get<global::app.module.identity.setting.@this>();
            await Assert.That(identities.Identity.CountRaw).IsEqualTo(1);
            var identity = await app.Identity();
            await Assert.That(signed.Signature!.Identity.ToString()).IsEqualTo(identity.PublicKey);
            await Assert.That(identity.Secret).IsNotNull();

            // read again from the store, as a next run reads them: the rows are the app's, signed by the key they hold
            await using var again = global::PLang.Tests.Root.App(root);
            var stored = await again.actor.list.System.Setting.Get<global::app.module.identity.setting.@this>();
            var first = (Identity)stored.Identity.Items(again.actor.list.System.Context).Single().Peek()!;
            await Assert.That(first.PublicKey).IsEqualTo(identity.PublicKey);
            await Assert.That(first.Secret?.Characters).IsEqualTo(identity.Secret!.Characters);
            await Assert.That((await again.Identity()).PublicKey).IsEqualTo(identity.PublicKey);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // an identity archived after it signed a settings row: the row is still read; a snapshot it signed does not resume
    [Test] public async Task AnArchivedIdentity_StillOwnsItsRows_ButNotItsSnapshots()
    {
        var root = Folder();
        try
        {
            // real signing: each identity made has a key of its own
            await using var app = global::PLang.Tests.Root.App(root);
            var user = app.actor.list.User;
            var context = user.Context;
            async Task<global::app.data.@this> Run(string line) => await (await context.Action(line)).Start(context);

            await (await Run("identity.get()")).IsSuccess();
            var oldKey = (await app.Identity()).PublicKey;
            // a row and a snapshot the old identity signs
            var system = app.actor.list.System;
            await (await system.Setting.Load()).IsSuccess();
            var signing = (global::app.module.signing.setting.@this)(await system.Setting.Get<global::app.module.signing.setting.@this>()).Copy();
            signing.Expiry = TimeSpan.FromMinutes(7);
            await (await system.Setting.Save(signing)).IsSuccess();
            var snapshot = await app.Snapshot(context);
            await snapshot.IsSuccess();

            await (await Run("identity.create(Name=\"next\", Default=true)")).IsSuccess();
            await (await Run("identity.archive(Name=\"default\")")).IsSuccess();
            await Assert.That((await app.Identity()).PublicKey).IsNotEqualTo(oldKey);

            // the row the old identity signed is still read, as the settings build it again
            await Assert.That((TimeSpan)(await system.Setting.Get<global::app.module.signing.setting.@this>()).Expiry).IsEqualTo(TimeSpan.FromMinutes(7));

            await context.Variable.Set("snap", snapshot);
            var resumed = await Run("snapshot.resume(Snapshot=%snap%)");
            await Assert.That(resumed.Error?.Key).IsEqualTo("SnapshotNotTheApps");
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // after `set default identity`, the next read of %MyIdentity% is the new one; a variable set from %MyIdentity% before
    // holds the identity it was, as content; a signature made before keeps the identity that signed it
    [Test] public async Task SetDefault_TheNextReadIsTheNewOne_AVariableSetBeforeHoldsTheOld_AndASignatureKeepsItsSigner()
    {
        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root);
            var context = app.actor.list.User.Context;
            async Task<global::app.data.@this> Run(string line) => await (await context.Action(line)).Start(context);
            async Task<string> Name(string variable) => (await (await context.Variable.Get(variable)).Get("name"))!.Peek()!.ToString()!;

            await (await Run("identity.create(Name=\"first\")")).IsSuccess();
            await (await Run("identity.create(Name=\"second\")")).IsSuccess();
            await (await Run("variable.set(Name=%me%, Value=%MyIdentity%)")).IsSuccess();
            await context.Variable.Set("x", context.Text("a value"));
            var signed = await Run("signing.sign(Data=%x%)");
            await signed.IsSuccess();
            var first = await app.Identity();
            await Assert.That(first.Name).IsEqualTo("first");
            await Assert.That(await Name("me")).IsEqualTo("first");

            await (await Run("identity.setDefault(Name=\"second\")")).IsSuccess();

            await Assert.That(await Name("MyIdentity")).IsEqualTo("second");
            await Assert.That(await Name("me")).IsEqualTo("first");
            // the signature made before names the identity that signed it
            await Assert.That(signed.Signature!.Identity.ToString()).IsEqualTo(first.PublicKey);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // a signed %MyIdentity% holds the identity it was at signing: a signed %MyIdentity%, a signed %me% set from it and a
    // signed %Now% each verify after `set default identity`; %MyIdentity% then answers the second, %me% still the first
    [Test] public async Task ASignedMyIdentity_HoldsTheIdentityAtSigning_AndVerifies_AfterSetDefault()
    {
        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root);
            var context = app.actor.list.User.Context;
            async Task<global::app.data.@this> Run(string line) => await (await context.Action(line)).Start(context);
            async Task<string> Name(string variable) => (await (await context.Variable.Get(variable)).Get("name"))!.Peek()!.ToString()!;

            await (await Run("identity.create(Name=\"first\")")).IsSuccess();
            await (await Run("identity.create(Name=\"second\")")).IsSuccess();
            await (await Run("variable.set(Name=%me%, Value=%MyIdentity%)")).IsSuccess();
            foreach (var (variable, signed) in new[] { ("MyIdentity", "a"), ("me", "b"), ("Now", "c") })
            {
                var made = await Run($"signing.sign(Data=%{variable}%)");
                await made.IsSuccess();
                await context.Variable.Set(signed, made);
            }

            await (await Run("identity.setDefault(Name=\"second\")")).IsSuccess();

            var failed = new List<string>();
            foreach (var signed in new[] { "a", "b", "c" })
                if (!(await Run($"signing.verify(Data=%{signed}%)")).Success) failed.Add(signed);
            await Assert.That(failed).IsEmpty();
            await Assert.That(await Name("MyIdentity")).IsEqualTo("second");
            await Assert.That(await Name("me")).IsEqualTo("first");
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // `create identity alice` on a fresh app makes alice the identity the app signs as, and no other: no 'default'
    // beside her, her key held before her row is saved, so the row is signed by her
    [Test] public async Task TheFirstCreate_OnAFreshApp_IsTheAppsIdentity_AndNoOther()
    {
        var root = Folder();
        try
        {
            await using (var app = global::PLang.Tests.Root.App(root))
            {
                var context = app.actor.list.User.Context;
                var made = await (await context.Action("identity.create(Name=\"alice\")")).Start(context);
                await made.IsSuccess();
                var alice = (Identity)made.Peek()!;

                var identities = await app.actor.list.System.Setting.Get<global::app.module.identity.setting.@this>();
                var names = identities.Identity.Items(context).Select(row => ((Identity)row.Peek()!).Name).ToList();
                await Assert.That(names).IsEquivalentTo(new[] { "alice" });
                var mine = (await (await context.Variable.Get("MyIdentity")).Held())!;
                await Assert.That(await mine.Compare(alice, context)).IsEqualTo(global::app.data.Comparison.Equal);
                await Assert.That((await app.Identity()).Secret).IsNotNull();
            }

            // the next run reads the rows alice signed as the app's
            await using var next = global::PLang.Tests.Root.App(root);
            var read = await next.Identity();
            await Assert.That(read.Name).IsEqualTo("alice");
            // the identity reads itself back by its tags, whole: its created time and its private key too
            await Assert.That(read.Created).IsNotNull();
            await Assert.That(read.Secret).IsNotNull();
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // each read of %MyIdentity% is a new Data holding the identity itself: nothing holds a stand-in (the identity holds no
    // actor, no context) and nothing blocks on async; a read after `set default identity` is the new one
    [Test] public async Task EachReadOfMyIdentity_IsANewDataHoldingTheIdentityItself()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        var held = typeof(Identity).GetFields(all).Select(field => field.FieldType)
            .Where(type => typeof(global::app.actor.@this).IsAssignableFrom(type) || typeof(global::app.actor.context.@this).IsAssignableFrom(type));
        await Assert.That(held).IsEmpty();

        var root = Folder();
        try
        {
            await using var app = global::PLang.Tests.Root.App(root).Testing();
            var context = app.actor.list.User.Context;
            async Task<global::app.data.@this> Run(string line) => await (await context.Action(line)).Start(context);
            await (await Run("identity.create(Name=\"first\")")).IsSuccess();
            await (await Run("identity.create(Name=\"second\")")).IsSuccess();

            var read = await context.Variable.Get("MyIdentity");
            var again = await context.Variable.Get("MyIdentity");
            await Assert.That(ReferenceEquals(read, again)).IsFalse();
            await Assert.That(read.Peek()).IsTypeOf<Identity>();
            var first = await app.Identity();
            await Assert.That(((Identity)read.Peek()!).PublicKey).IsEqualTo(first.PublicKey);

            await (await Run("identity.setDefault(Name=\"second\")")).IsSuccess();
            var second = await app.Identity();
            await Assert.That(((Identity)(await context.Variable.Get("MyIdentity")).Peek()!).PublicKey).IsEqualTo(second.PublicKey);
            // a read held before the switch is the identity it was
            await Assert.That(((Identity)read.Peek()!).PublicKey).IsEqualTo(first.PublicKey);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }
}
