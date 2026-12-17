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
            : new Identity("x", context.Text(privateKey), type) { PublicKey = publicKey };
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
            await using var app = new global::app.@this(root).Testing();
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
            await using var app = new global::app.@this(root).Testing();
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
            await using var app = new global::app.@this(root).Testing().Consenting();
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

    // in a local start the User acts for the app, the same identity: %Identity% is %MyIdentity%, and the same identity
    // read twice is the same identity
    [Test] public async Task ALocalStartsUser_ActsForTheApp_TheSameIdentity()
    {
        var root = Folder();
        try
        {
            await using var app = new global::app.@this(root).Testing().Consenting();
            app.actor.list.User.Identity = app.actor.list.System.Identity;
            var context = app.actor.list.User.Context;

            // as `==` compares them: the values held, the identity driving
            var identity = (await (await context.Variable.Get("Identity")).Held())!;
            var mine = (await (await context.Variable.Get("MyIdentity")).Held())!;
            await Assert.That(await identity.Compare(mine, context)).IsEqualTo(global::app.data.Comparison.Equal);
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
            await using var app = new global::app.@this(root).Consenting();
            var context = app.actor.list.User.Context;
            var mine = await context.Variable.Get("MyIdentity");
            var identity = await app.Identity();
            // the key as the json writer writes it ('+' escaped), so a key with one can't hide from the check
            var key = System.Text.Json.JsonSerializer.Serialize(identity.Secret!.ToString()).Trim('"');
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

    // nothing is read at the app's start: the first sign asks the identity code, and a first run's identity row is signed
    // by the identity it holds, with its key, so nothing waits on itself
    [Test] public async Task TheFirstSign_MakesTheIdentity_ItsRowSignedByIt()
    {
        var root = Folder();
        try
        {
            await using var app = new global::app.@this(root).Consenting();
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
            await using var again = new global::app.@this(root).Consenting();
            var stored = await again.actor.list.System.Setting.Get<global::app.module.identity.setting.@this>();
            var first = (Identity)stored.Identity.Items(again.actor.list.System.Context).Single().Peek()!;
            await Assert.That(first.PublicKey).IsEqualTo(identity.PublicKey);
            await Assert.That(first.Secret?.ToString()).IsEqualTo(identity.Secret!.ToString());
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
            var secret = System.IO.Path.Combine(root, "secret.txt");
            System.IO.File.WriteAllText(secret, "kept");
            // real signing: each identity made has a key of its own
            await using var app = new global::app.@this(root).Consenting();
            var user = app.actor.list.User;
            var context = user.Context;
            async Task<global::app.data.@this> Run(string line) => await (await context.Action(line)).Start(context);

            await (await Run("identity.get()")).IsSuccess();
            var oldKey = (await app.Identity()).PublicKey;
            // a row and a snapshot the old identity signs
            await (await user.Permission.Add(new global::app.data.@this<global::app.type.item.permission.@this>("",
                global::app.type.item.permission.@this.Request(user, secret, global::app.type.item.permission.Verb.read), context: context),
                persist: true)).IsSuccess();
            var snapshot = await app.Snapshot(context);
            await snapshot.IsSuccess();

            await (await Run("identity.create(Name=\"next\", Default=true)")).IsSuccess();
            await (await Run("identity.archive(Name=\"default\")")).IsSuccess();
            await Assert.That((await app.Identity()).PublicKey).IsNotEqualTo(oldKey);

            // the row the old identity signed is still read, as the settings build it again
            await Assert.That(await user.Permission.Find(context.File(secret), global::app.type.item.permission.Verb.read)).IsNotNull();

            await context.Variable.Set("snap", snapshot);
            var resumed = await Run("snapshot.resume(Snapshot=%snap%)");
            await Assert.That(resumed.Error?.Key).IsEqualTo("SnapshotNotTheApps");
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // after `set default identity`, %MyIdentity% and a local run's %Identity% are the new one at once, and so is a
    // variable set from %MyIdentity% before; a signature made before keeps the identity that signed it
    [Test] public async Task SetDefault_IsSeenAtOnce_ByEveryReference_AndASignatureKeepsItsSigner()
    {
        var root = Folder();
        try
        {
            await using var app = new global::app.@this(root).Consenting();
            var user = app.actor.list.User;
            // a local start: the User acts for the app
            user.Identity = app.actor.list.System.Identity;
            var context = user.Context;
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
            await Assert.That(await Name("Identity")).IsEqualTo("second");
            await Assert.That(await Name("me")).IsEqualTo("second");
            // the signature made before names the identity that signed it
            await Assert.That(signed.Signature!.Identity.ToString()).IsEqualTo(first.PublicKey);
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
            await using (var app = new global::app.@this(root).Consenting())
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
            await using var next = new global::app.@this(root).Consenting();
            await Assert.That((await next.Identity()).Name).IsEqualTo("alice");
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }

    // %MyIdentity% holds nothing: writing it, reading %MyIdentity.publicKey% and comparing it each ask the identity code,
    // and nothing holds an actor or blocks on async
    [Test] public async Task MyIdentity_HoldsNothing_EachDoorAsksTheIdentityCode()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        await Assert.That(typeof(global::app.module.identity.Self).GetFields(all)).IsEmpty();
        var held = typeof(Identity).GetFields(all).Select(field => field.FieldType)
            .Where(type => typeof(global::app.actor.@this).IsAssignableFrom(type) || typeof(global::app.actor.context.@this).IsAssignableFrom(type));
        await Assert.That(held).IsEmpty();

        var root = Folder();
        try
        {
            await using var app = new global::app.@this(root).Testing().Consenting();
            var context = app.actor.list.User.Context;
            async Task<global::app.data.@this> Run(string line) => await (await context.Action(line)).Start(context);
            await (await Run("identity.create(Name=\"first\")")).IsSuccess();
            await (await Run("identity.create(Name=\"second\")")).IsSuccess();
            var pointer = app.actor.list.System.Identity!;
            await Assert.That(pointer).IsTypeOf<global::app.module.identity.Self>();
            var mine = context.Ok(pointer);

            async Task<string> Written()
            {
                using var stream = new System.IO.MemoryStream();
                await (await app.type.list.Plang.Encode(stream, mine, context, global::app.View.Out)).IsSuccess();
                return System.Text.Encoding.UTF8.GetString(stream.ToArray());
            }
            async Task<string> Member() => (await (await mine.Get("publicKey"))!.Value())!.ToString()!;

            var first = await app.Identity();
            await Assert.That(await Written()).Contains(first.PublicKey);
            await Assert.That(await Member()).IsEqualTo(first.PublicKey);
            await Assert.That(await pointer.Compare(first, context)).IsEqualTo(global::app.data.Comparison.Equal);

            // the same pointer, after the default moved: each door asks again
            await (await Run("identity.setDefault(Name=\"second\")")).IsSuccess();
            var second = await app.Identity();
            await Assert.That(await Written()).Contains(second.PublicKey);
            await Assert.That(await Member()).IsEqualTo(second.PublicKey);
            await Assert.That(await pointer.Compare(second, context)).IsEqualTo(global::app.data.Comparison.Equal);
            await Assert.That(await second.Compare(pointer, context)).IsEqualTo(global::app.data.Comparison.Equal);
        }
        finally { System.IO.Directory.Delete(root, recursive: true); }
    }
}
