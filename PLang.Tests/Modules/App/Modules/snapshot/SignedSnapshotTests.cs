using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.snapshot;

/// <summary>
/// A snapshot is signed by the app that saved it, in its own view, and a run goes on only from one this app signed as
/// it is, carried in a .plang file or a db row alike. One read from a file goes on once, however old it is when its
/// signer named no end; one that arrived in a message has a window too. A row of the app's own store has neither. It is refused when it is unsigned, changed, past its signature's end, or signed
/// by an identity that is not one of the app's own.
/// </summary>
public class SignedSnapshotTests
{
    // An app that signs for real (ed25519), its identities those the provider given answers (the shared test keypair by
    // default, so two apps made so are the same signer).
    private static global::app.@this App(global::app.module.identity.code.IIdentity? identities = null)
    {
        var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-signed-" + System.Guid.NewGuid().ToString("N")[..8]));
        app.Test().list.Open(app.actor.list.User);
        app.Code.Register(identities ?? new global::PLang.Tests.Shared.TestIdentity { IsBuiltIn = true });
        app.Code.SetDefault<global::app.module.identity.code.IIdentity>(identities?.Name ?? "test-identity");
        return app;
    }

    // Goal G: two steps, each setting a variable, then a step answering what the run saw (a resumed run's memory is its
    // own app's); the same goal (and hash) in every app that holds it.
    private static Task<Step> Holds(global::app.@this app)
        => Holds(app, "variable.set(Name=%s0%, Value=\"first\")", "variable.set(Name=%s1%, Value=\"second\")",
            "goal.return(Data={\"s1\": %s1%, \"note\": %note%})");

    // Goal G with these steps, its second handed back
    private static async Task<Step> Holds(global::app.@this app, params string[] lines)
    {
        var context = app.actor.list.User.Context;
        var goal = new Goal(app.type.list) { Name = "G", Path = global::app.type.item.path.@this.Resolve("/G.goal", context) };
        Step? second = null;
        foreach (var (index, line) in lines.Index())
        {
            var step = new Step(app.type.list) { Goal = goal, Index = index, Text = line };
            step.Code.Add((await context.Action(line)).In(step));
            goal.Step.Add(step);
            if (index == 1) second = step;
        }
        app.goal.list.Add(goal);
        return second!;
    }

    // What the resumed run answers it saw.
    private static async Task<string?> Saw(global::app.data.@this result, string name)
    {
        await result.IsSuccess();
        return (await (await result.Get(name)).Value())?.ToString();
    }

    // `save snapshot`, run where G's second step stands, after a note was set.
    private static async Task<global::app.data.@this> Saved(global::app.@this app) => await Saved(app, await Holds(app));

    // `save snapshot`, run where step stands, after a note was set.
    private static async Task<global::app.data.@this> Saved(global::app.@this app, Step step)
    {
        var context = app.actor.list.User.Context;
        await context.Variable.Set("note", "original");
        // as a run stands in it: the goal's frame, its step's, then its action's
        await using var running = context.call.Push(step.Goal!, await context.call.Setting());
        await using var frame = context.call.Push(step, await context.call.Setting());
        await using var call = context.call.Push(step.Code[0], await context.call.Setting(), context.Variable);
        var saved = await new global::app.module.snapshot.save(context).Start();
        await call.DisposeAsync();
        await frame.DisposeAsync();
        await running.DisposeAsync();
        return saved;
    }

    private static async Task<byte[]> Plang(global::app.data.@this data, global::app.actor.context.@this context)
    {
        using var file = new MemoryStream();
        await (await context.App.type.list.Format("plang")!.Encode(file, data, context)).IsSuccess();
        return file.ToArray();
    }

    private static Task<global::app.data.@this> Read(byte[] file, global::app.actor.context.@this context)
        => context.App.type.list.Format("plang")!.Decode(file, context, "snap");

    private static async Task<global::app.data.@this> Resume(global::app.data.@this snapshot, global::app.actor.context.@this context)
    {
        await context.Variable.Set("snap", snapshot);
        return await (await context.Action("snapshot.resume(Snapshot=%snap%)")).Start(context);
    }

    [Test]
    public async Task AFreshApp_GoesOn_FromTheFirstAppsSignedPlang()
    {
        await using var first = App();
        var file = await Plang(await Saved(first), first.actor.list.User.Context);

        await using var fresh = App();
        await Holds(fresh);
        var context = fresh.actor.list.User.Context;
        var read = await Read(file, context);
        await read.IsSuccess();

        var result = await Resume(read, context);
        await Assert.That(await Saw(result, "s1")).IsEqualTo("second");
        await Assert.That(await Saw(result, "note")).IsEqualTo("original");
    }

    // the list of a program's variables holds variables: a run that holds one still goes on
    [Test]
    public async Task ASavedRunHoldingVariables_GoesOn()
    {
        await using var first = App();
        var step = await Holds(first);
        var saving = first.actor.list.User.Context;
        await (await (await saving.Action("variable.set(Name=%held%, Value=%!app.variable.list%)")).Start(saving)).IsSuccess();
        var file = await Plang(await Saved(first, step), saving);
        await Assert.That(System.Text.Encoding.UTF8.GetString(file)).Contains("{\"type\":{\"name\":\"variable\"},\"value\":\"%");

        await using var fresh = App();
        await Holds(fresh);
        var context = fresh.actor.list.User.Context;
        var read = await Read(file, context);
        await read.IsSuccess();

        var result = await Resume(read, context);
        await Assert.That(await Saw(result, "s1")).IsEqualTo("second");
        await Assert.That(await Saw(result, "note")).IsEqualTo("original");
    }

    // who sent a value read from a file with a note on it is a signature over the app's own record: a run that holds it, as
    // it is or in a dict, goes on, and it still holds for what it is over
    [Test]
    [Arguments("%back!sender%", "%who%")]
    [Arguments("{\"s\": %back!sender%}", "%who.s%")]
    public async Task ARunThatHoldsWhoSentAFilesValue_GoesOn_AndItIsVerified(string held, string asked)
    {
        string[] lines = ["variable.set(Name=%s0%, Value=\"first\")", "variable.set(Name=%s1%, Value=\"second\")",
            $"signing.verify(Data={asked})"];
        await using var first = App();
        var context = first.actor.list.User.Context;
        foreach (var line in new[]
        {
            "variable.set(Name=%order%, Value={\"total\": 42})", "variable.set(Name=%order!note%, Value=\"note-whole\")",
            "file.save(Path=\"order.plang\", Value=%order%)",
        })
            await (await (await context.Action(line)).Start(context)).IsSuccess();
        await context.Variable.Set("back", await (await context.Action("file.read(Path=\"order.plang\")")).Start(context));
        await (await (await context.Action($"variable.set(Name=%who%, Value={held})")).Start(context)).IsSuccess();
        var file = await Plang(await Saved(first, await Holds(first, lines)), context);
        await Assert.That(System.Text.Encoding.UTF8.GetString(file)).Contains("note-whole");

        await using var fresh = App();
        await Holds(fresh, lines);
        var later = fresh.actor.list.User.Context;
        var read = await Read(file, later);
        await read.IsSuccess();

        await (await Resume(read, later)).IsSuccess();
    }

    // a contract says what a signature is for: the app's own with any is no word that it saved this run
    [Test]
    public async Task OneTheAppSignedWithAContract_IsNotGoneOnWith()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var saved = await Saved(app);
        var identity = (Identity)(await (await app.actor.list.System.Identity(context)).Value())!;
        var contracts = new global::app.data.@this<global::app.type.item.list.@this>("",
            global::PLang.Tests.Shared.Make.List(new List<string> { "approved" }, context), context: context);
        var signed = await identity.Sign(saved.Copy(), global::app.View.Snapshot, null, contracts, context);
        await signed.IsSuccess();

        await Assert.That((await Resume(signed, context)).Error?.Key).IsEqualTo("SnapshotNotTheApps");
    }

    // a program that got a key, or named one, and goes on later holds the same ones
    [Test]
    public async Task ARunThatHoldsEncryptionKeys_GoesOnWithTheSameOnes()
    {
        string[] lines = ["variable.set(Name=%s0%, Value=\"first\")", "variable.set(Name=%s1%, Value=\"second\")",
            "goal.return(Data={\"half\": %got.publicKey%, \"name\": %named.name%})"];
        await using var first = App();
        var context = first.actor.list.User.Context;
        var got = await (await context.Action("key.get()")).Start(context);
        var key = (global::app.module.crypto.type.encryption.key.@this)(await got.Value())!;
        await context.Variable.Set("got", got);
        await (await (await context.Action("variable.set(Name=%named%, Value=\"work\", Type=\"encryption.key\")")).Start(context)).IsSuccess();
        var file = await Plang(await Saved(first, await Holds(first, lines)), context);

        await using var fresh = App();
        await Holds(fresh, lines);
        var later = fresh.actor.list.User.Context;
        var read = await Read(file, later);
        await read.IsSuccess();

        var result = await Resume(read, later);
        await Assert.That(await Saw(result, "half")).IsEqualTo(key.PublicKey);
        await Assert.That(await Saw(result, "name")).IsEqualTo("work");
    }

    // The road a program takes: `save %run% to file 'run.plang'`, then `read file 'run.plang', write to %snap%`. The
    // read holds the file; when it opens, the variable takes what was read whole, its signature with it.
    [Test]
    public async Task APlangReadThroughAFile_GoesOn()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("run", await Saved(app));
        await (await (await context.Action("file.save(Path=\"run.plang\", Value=%run%)")).Start(context)).IsSuccess();
        await context.Variable.Set("s1", "not yet");

        var read = await (await context.Action("file.read(Path=\"run.plang\")")).Start(context);
        await read.IsSuccess();

        var result = await Resume(read, context);
        await Assert.That(await Saw(result, "s1")).IsEqualTo("second");
        // the run went on in its own app: the asker's %s1% is as it set it
        await Assert.That(await context.Variable.GetValue("s1")).IsEqualTo("not yet");
    }

    // A .plang read through a file and used twice is one arrival: the first use's read is the variable's, so the second
    // neither decodes it again nor presents its signature again (no NonceReplay)
    [Test]
    public async Task APlangReadThroughAFile_UsedTwice_IsOneArrival()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("run", await Saved(app));
        await (await (await context.Action("file.save(Path=\"run.plang\", Value=%run%)")).Start(context)).IsSuccess();
        var read = await (await context.Action("file.read(Path=\"run.plang\")")).Start(context);
        await read.IsSuccess();
        await context.Variable.Set("snap", read);
        global::app.data.@this Use() => new("snap", new global::app.type.item.variable.@this("snap", app.type.list), context: context);

        var first = Use();
        await first.Value();
        await first.IsSuccess();
        var second = Use();
        await second.Value();
        await second.IsSuccess();
    }

    // What a .plang holds beside the value comes back through a file read too: its properties (`!`) and what a program
    // added to the value (`.`).
    [Test]
    public async Task APlangReadThroughAFile_KeepsItsPropertiesAndAddedProperties()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var value = new global::app.data.@this("x", "box", context: context);
        value.Properties["colour"] = "red";
        value.Property.Add("lang", new global::app.data.@this("lang", "is", context: context));
        await context.Variable.Set("x", value);
        await (await (await context.Action("file.save(Path=\"x.plang\", Value=%x%)")).Start(context)).IsSuccess();

        await context.Variable.Set("y", await (await context.Action("file.read(Path=\"x.plang\")")).Start(context));
        await Assert.That(await context.Variable.GetValue("y")).IsEqualTo("box");

        // the app's own file keeps what is about the value, and what is on it
        await Assert.That((await context.Variable.GetValue("y!colour"))?.ToString()).IsEqualTo("red");
        await Assert.That(await context.Variable.GetValue("y.lang")).IsEqualTo("is");
    }

    // a saved run is what plang keeps: what is about its values goes on with it, a file between
    [Test]
    public async Task ASavedRun_KeepsWhatIsAboutItsValues()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        const string answer = "goal.return(Data={\"tag\": %other!tag%})";
        var step = await Holds(app, "variable.set(Name=%s0%, Value=\"first\")", "variable.set(Name=%s1%, Value=\"second\")", answer);
        await context.Variable.Set("other", "value");
        await Did(context, "variable.set(Name=%other!tag%, Value=\"about\")");
        var file = await Plang(await Saved(app, step), context);

        await using var fresh = App();
        await Holds(fresh, "variable.set(Name=%s0%, Value=\"first\")", "variable.set(Name=%s1%, Value=\"second\")", answer);
        var next = fresh.actor.list.User.Context;
        var result = await Resume(await Read(file, next), next);

        await Assert.That(await Saw(result, "tag")).IsEqualTo("about");
    }

    // A snapshot read from a file arrives, as any signed value from outside does: it goes on once, the same file again is
    // replay, and signed again by a step it goes on as a new arrival.
    [Test]
    public async Task APlangFile_GoesOnOnce_AndAgainOnlyResigned()
    {
        await using var first = App();
        var file = await Plang(await Saved(first), first.actor.list.User.Context);

        await using var fresh = App();
        await Holds(fresh);
        var context = fresh.actor.list.User.Context;

        var arrived = await Read(file, context);
        await (await Resume(arrived, context)).IsSuccess();
        // the same file read again never arrives: its read is the replay
        var again = await Read(file, context);
        await again.IsFailure();
        await Assert.That(again.Error!.Key).IsEqualTo("NonceReplay");

        await context.Variable.Set("kept", arrived);
        var resigned = await (await context.Action("signing.sign(Data=%kept%)")).Start(context);
        await resigned.IsSuccess();
        await (await Resume(await Read(await Plang(resigned, context), context), context)).IsSuccess();
    }

    [Test]
    public async Task AStoreRow_Verifies_AsAFileDoes()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await (await app.store.Set("snapshots", "run", await Saved(app))).IsSuccess();

        var row = await app.store.Get<global::app.snapshot.@this>("snapshots", "run");
        await row.IsSuccess();
        await Assert.That(row.Signature).IsNotNull();
        await (await Resume(row, context)).IsSuccess();
    }

    [Test]
    public async Task AHandEdit_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var file = System.Text.Encoding.UTF8.GetString(await Plang(await Saved(app), context));
        await Assert.That(file).Contains("original");

        // the read checks the signature it set: an edit is the read's failure, and nothing reaches resume
        var read = await Read(System.Text.Encoding.UTF8.GetBytes(file.Replace("original", "changed!")), context);
        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    // A program that edits its snapshot vouches for the edit by signing it again, by its own step: the step's sign hashes
    // the snapshot in the snapshot's own view, the one a verify re-hashes it in. A step index writes differently on the
    // wire than in the snapshot, so a sign in the wire's view would never verify.
    [Test]
    public async Task AnEditedSnapshot_SignedAgainByAStep_Verifies()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("snap", await Saved(app));
        await (await (await context.Action("variable.set(Name=%snap.app.actor.list.user.context.call.current.caller.index%, Value=0)")).Start(context)).IsSuccess();

        var signed = await (await context.Action("signing.sign(Data=%snap%)")).Start(context);
        await signed.IsSuccess();
        await context.Variable.Set("signed", signed);

        await (await (await context.Action("signing.verify(Data=%signed%)")).Start(context)).IsSuccess();
    }

    // The frame a snapshot's text holds as current: its record's value.
    private static System.Text.Json.Nodes.JsonObject Current(System.Text.Json.Nodes.JsonNode node)
    {
        if (node is System.Text.Json.Nodes.JsonObject json)
        {
            if (json["current"] is System.Text.Json.Nodes.JsonObject current) return current["value"]!.AsObject();
            foreach (var (_, child) in json)
                if (child != null && Find(child) is { } found) return found;
        }
        return null!;
        static System.Text.Json.Nodes.JsonObject? Find(System.Text.Json.Nodes.JsonNode child) => Current(child);
    }

    // Where a run goes on is two numbers in its snapshot, each its frame's own: the step's frame's index and the action's.
    // A program edits both, signs the snapshot again, and the run goes on exactly there — the steps before it are not run
    // again. The edit changes the snapshot alone: the live goal is as it was, the snapshot written again is the one saved
    // with those two numbers changed, and a frame's number is set, not added beside it.
    [Test]
    public async Task AnEditedPlace_SignedAgain_IsWhereTheRunGoesOn_AndTheLiveGoalIsUntouched()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var goal = new Goal(app.type.list) { Name = "P", Path = global::app.type.item.path.@this.Resolve("/P.goal", context) };
        foreach (var (index, line) in new[] { (0, "variable.set(Name=%a%, Value=\"0\")"), (1, "variable.set(Name=%b%, Value=\"1\")"),
                     (2, "goal.return(Data={\"a\": %a%, \"b\": %b%})") })
        {
            var step = new Step(app.type.list) { Goal = goal, Index = index, Text = line };
            step.Code.Add((await context.Action(line)).In(step));
            goal.Step.Add(step);
        }
        app.goal.list.Add(goal);
        await context.Variable.Set("a", "before");
        await context.Variable.Set("b", "before");
        global::app.data.@this saved;
        await using (context.call.Push(goal, await context.call.Setting()))
        await using (context.call.Push(goal.Step[0], await context.call.Setting()))
        await using (context.call.Push(goal.Step[0].Code[0], await context.call.Setting(), context.Variable))
            saved = await new global::app.module.snapshot.save(context).Start();
        var before = System.Text.Json.Nodes.JsonNode.Parse(await ((await saved.Value()) as global::app.snapshot.@this)!.Text(context))!;
        await context.Variable.Set("snap", saved);

        foreach (var line in new[] { "variable.set(Name=%snap.app.actor.list.user.context.call.current.caller.index%, Value=2)",
                     "variable.set(Name=%snap.app.actor.list.user.context.call.current.index%, Value=0)" })
            await (await (await context.Action(line)).Start(context)).IsSuccess();

        // the live goal is as it was
        for (var at = 0; at < 3; at++) await Assert.That(goal.Step[at].Index).IsEqualTo(at);
        // the snapshot written again is the one saved, its step's place now 2 — nothing added, no frame of the edit's own
        var after = System.Text.Json.Nodes.JsonNode.Parse(await ((await (await context.Variable.Get("snap")).Value()) as global::app.snapshot.@this)!.Text(context))!;
        await Assert.That(Current(after).ContainsKey("property")).IsFalse();
        Current(before)["caller"]!["value"]!["index"] = 2;
        await Assert.That(System.Text.Json.Nodes.JsonNode.DeepEquals(before, after)).IsTrue();

        var signed = await (await context.Action("signing.sign(Data=%snap%)")).Start(context);
        await signed.IsSuccess();
        var result = await Resume(signed, context);

        await Assert.That(await Saw(result, "a")).IsEqualTo("before");
        await Assert.That(await Saw(result, "b")).IsEqualTo("before");
    }

    // A step's place in its goal is a birth fact, every app's that shares the goal: no plang path writes it — not the run's
    // own step, not the live step a snapshot's frame reaches. The frame's own number is the one a program sets.
    [Test]
    public async Task AStepsPlace_IsNoProgramsToWrite_InARunOrThroughASnapshot()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var step = await Holds(app);
        await using (context.call.Push(step.Goal!, await context.call.Setting()))
        await using (context.call.Push(step, await context.call.Setting()))
        {
            await (await context.Action("variable.set(Name=%!step.index%, Value=5)")).Start(context);
        }
        await Assert.That(step.Index).IsEqualTo(1);

        await context.Variable.Set("snap", await Saved(app));
        var live = await Holds(app);
        var reached = await (await context.Action("variable.set(Name=%snap.app.actor.list.user.context.call.current.caller.step.index%, Value=2)")).Start(context);

        await reached.IsFailure();
        await Assert.That(reached.Error!.Key).IsEqualTo("ReadOnly");

        // nor a goal or step a program holds: its name, a step's place and text are the goal's, every app's that shares it
        await context.Variable.Set("g", step.Goal);
        await context.Variable.Set("s", step);
        foreach (var line in new[] { "variable.set(Name=%g.name%, Value=\"Renamed\")", "variable.set(Name=%s.index%, Value=5)",
                     "variable.set(Name=%s.text%, Value=\"rewritten\")" })
        {
            var write = await (await context.Action(line)).Start(context);
            await write.IsFailure();
            await Assert.That(write.Error!.Key).IsEqualTo("ReadOnly");
        }
        await Assert.That(step.Goal!.Name).IsEqualTo("G");
        await Assert.That(step.Index).IsEqualTo(1);
        await Assert.That(step.Text).IsNotEqualTo("rewritten");
        foreach (var goal in app.goal.list.Items().OfType<Goal>())
            for (var at = 0; at < goal.Step.Count; at++) await Assert.That(goal.Step[at].Index).IsEqualTo(at);
    }

    // A saved row says its type only where its token can't: a plain text is its string, read back as text; a datetime, a
    // path, a kinded text and a typed null keep their type, and each reads back as what it was.
    [Test]
    public async Task ASavedRow_SaysItsType_OnlyWhereItsTokenCant()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var types = app.type.list;
        await context.Variable.Set("x", "before");
        await context.Variable.Set("when", new global::app.data.@this("when",
            new global::app.type.item.datetime.@this(new System.DateTimeOffset(2026, 5, 27, 12, 0, 0, System.TimeSpan.Zero), types[typeof(global::app.type.item.datetime.@this)]), context: context));
        await context.Variable.Set("where", new global::app.data.@this("where", global::app.type.item.path.@this.Resolve("/a.txt", context), context: context));
        await context.Variable.Set("md", new global::app.data.@this("md", "# hi", new global::app.type.@this("text", "md"), context: context));
        await context.Variable.Set("none", new global::app.data.@this("none", new global::app.type.item.@null.@this(types[typeof(global::app.type.item.text.@this)]), context: context));
        var saved = await Saved(app);
        var text = await ((await saved.Value()) as global::app.snapshot.@this)!.Text(context);
        var compact = System.Text.RegularExpressions.Regex.Replace(text, @"\s", "");

        await Assert.That(compact).Contains("\"x\":\"before\"");
        foreach (var name in new[] { "when", "where", "md", "none" })
            await Assert.That(compact).Contains($"\"{name}\":{{\"type\":");

        await using var fresh = App();
        await Holds(fresh);
        var into = fresh.actor.list.User.Context;
        await fresh.Restore(((await saved.Value()) as global::app.snapshot.@this)!, into);
        await Assert.That(await (await into.Variable.Get("x")).Value()).IsTypeOf<global::app.type.item.text.@this>();
        await Assert.That(await (await into.Variable.Get("when")).Value()).IsTypeOf<global::app.type.item.datetime.@this>();
        await Assert.That(await (await into.Variable.Get("where")).Value()).IsAssignableTo<global::app.type.item.path.@this>();
        await Assert.That((await into.Variable.Get("md")).Type!.kind.Name).IsEqualTo("md");
        await Assert.That((await into.Variable.Get("none")).Type!.Name).IsEqualTo("text");
    }

    // A snapshot's text with its signature layer's own keys left out, nothing else unwrapped or changed.
    private static System.Text.Json.Nodes.JsonNode? WithoutSignature(System.Text.Json.Nodes.JsonNode? node) => node switch
    {
        System.Text.Json.Nodes.JsonObject json => new System.Text.Json.Nodes.JsonObject(json
            .Where(row => row.Key is not ("signature" or "@schema" or "hash" or "nonce" or "created"))
            .Select(row => new KeyValuePair<string, System.Text.Json.Nodes.JsonNode?>(row.Key, WithoutSignature(row.Value)))),
        System.Text.Json.Nodes.JsonArray list => new System.Text.Json.Nodes.JsonArray(list.Select(WithoutSignature).ToArray()),
        _ => node?.DeepClone(),
    };

    // An edited snapshot kept again (a .plang file) is the saved bytes with the one value changed, byte for byte: it is
    // written in its own view whoever writes it, an untouched plain row stays bare, and so does the text a program set.
    [Test]
    public async Task AnEditedSnapshot_KeptAgain_IsTheSavedBytes_PlusTheEdit()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var saved = await Saved(app);
        var original = System.Text.Encoding.UTF8.GetString(await Plang(saved, context));
        await context.Variable.Set("snap", saved);

        await (await (await context.Action("variable.set(Name=%snap.app.actor.list.user.context.variable.row.note%, Value=\"EDITED\")")).Start(context)).IsSuccess();
        var edited = System.Text.Encoding.UTF8.GetString(await Plang(await context.Variable.Get("snap"), context));

        // the signature layers over them aside: the saved one has a step's under the send's, the edited one the send's
        var was = WithoutSignature(global::PLang.Tests.Shared.WireLayers.Record(System.Text.Json.Nodes.JsonNode.Parse(original)!))!.ToJsonString();
        var now = WithoutSignature(global::PLang.Tests.Shared.WireLayers.Record(System.Text.Json.Nodes.JsonNode.Parse(edited)!))!.ToJsonString();
        await Assert.That(was).DoesNotContain("\"app\":\"");    // the app written whole where it lives, never its key
        await Assert.That(now).Contains("\"note\":\"EDITED\"");
        await Assert.That(now.Replace("\"EDITED\"", "\"original\"")).IsEqualTo(was);
    }

    // An edit nobody signed again is refused: the edit drops the signature, so the snapshot is unsigned.
    [Test]
    public async Task AnEditedSnapshot_NotSignedAgain_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("snap", await Saved(app));
        await (await (await context.Action("variable.set(Name=%snap.app.actor.list.user.context.call.current.caller.index%, Value=0)")).Start(context)).IsSuccess();

        var result = await (await context.Action("snapshot.resume(Snapshot=%snap%)")).Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("SnapshotUnsigned");
    }

    [Test]
    public async Task AnotherAppsSnapshot_IsRefused()
    {
        await using var other = App(new Keys("other"));
        var file = await Plang(await Saved(other), other.actor.list.User.Context);

        await using var app = App();
        await Holds(app);
        var context = app.actor.list.User.Context;
        var result = await Resume(await Read(file, context), context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("SnapshotNotTheApps");
    }

    // what the app saved goes on for the app alone: sent back by somebody else, a goal that saves it makes it no more the app's
    [Test]
    public async Task TheAppsSnapshot_SentBackByAnotherAndSaved_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var file = await Plang(await Saved(app), context);
        await using var other = App(new Keys("other"));
        var theirs = other.actor.list.User.Context;
        var arrived = await Read(await Plang(await Read(file, theirs), theirs), context);
        await arrived.IsSuccess();
        await Assert.That((await Resume(arrived, context)).Error?.Key).IsEqualTo("SnapshotNotTheApps");

        var kept = await Read(await Plang(arrived, context), context);

        await kept.IsSuccess();
        await Assert.That((await Resume(kept, context)).Error?.Key).IsEqualTo("SnapshotNotTheApps");

        // nor by a sign step before the save
        var signed = await new global::app.goal.step.action.composed.@this(
            new global::app.module.signing.sign(context) { Data = arrived }, context).Start(context);
        await signed.IsSuccess();
        await Assert.That((await Resume(signed, context)).Error?.Key).IsEqualTo("SnapshotNotTheApps");
        kept = await Read(await Plang(signed, context), context);
        await kept.IsSuccess();
        await Assert.That((await Resume(kept, context)).Error?.Key).IsEqualTo("SnapshotNotTheApps");
    }

    [Test]
    public async Task ASnapshotSignedByAnArchivedIdentity_IsRefused()
    {
        var keys = new Keys("signer");
        await using var signer = App(keys);
        var file = await Plang(await Saved(signer), signer.actor.list.User.Context);

        await using var app = App(keys.Archived());
        await Holds(app);
        var context = app.actor.list.User.Context;
        var result = await Resume(await Read(file, context), context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("SnapshotNotTheApps");
    }

    [Test]
    public async Task AnUnsignedSnapshot_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        // every snapshot the app takes is signed: one that isn't was made some other way
        var result = await Resume(new global::app.data.@this("snap", context.EmptySnapshot(), context: context), context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("SnapshotUnsigned");
    }

    // A resumed run that changes a list and a dict it was saved with changes its own: the same snapshot resumed again starts
    // from what was saved.
    [Test]
    public async Task ASnapshotResumedTwice_StartsFromWhatWasSaved_BothTimes()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("items", new List<object?> { "saved" });
        await context.Variable.Set("row", new Dictionary<string, object?> { ["name"] = "saved" });
        var saved = await Saved(app, await Holds(app, "variable.set(Name=%s0%, Value=\"first\")",
            "list.add(ListName=%items%, Value=\"added\")", "variable.set(Name=%before%, Value=%row.name%)",
            "variable.set(Name=%row.name%, Value=\"changed\")",
            "goal.return(Data={\"items\": %items%, \"before\": %before%, \"row\": %row%})"));

        foreach (var _ in new[] { 1, 2 })
        {
            var result = await Resume(saved, context);
            await result.IsSuccess();
            var items = (global::app.type.item.list.@this)(await (await result.Get("items")).Value())!;
            await Assert.That(items.CountRaw).IsEqualTo(2);
            await Assert.That(await Saw(result, "before")).IsEqualTo("saved");
            await Assert.That(await Saw(result, "row.name")).IsEqualTo("changed");
        }
    }

    // The run as saved, signed that long ago, written to name in the app's folder
    private static async Task Kept(global::app.@this app, string name, TimeSpan ago)
    {
        var context = app.actor.list.User.Context;
        var saved = await Saved(app);
        await saved.IsSuccess();
        await Put(app, name, await saved.Earlier(ago).AsSigned());
    }

    private static async Task Put(global::app.@this app, string name, byte[] bytes)
    {
        Directory.CreateDirectory(app.filesystem.root.Absolute);
        await File.WriteAllBytesAsync(Path.Combine(app.filesystem.root.Absolute, name), bytes);
    }

    // A snapshot in a file is good when its signer named no end: read and gone on from past a message's window.
    [Test]
    public async Task ASnapshotInAFile_SignedPastAMessagesWindow_GoesOn()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await Kept(app, "run.plang", TimeSpan.FromMinutes(6));

        var read = await (await context.Action("file.read(Path=\"run.plang\")")).Start(context);
        await read.IsSuccess();

        await Assert.That(await Saw(await Resume(read, context), "s1")).IsEqualTo("second");
    }

    // The same snapshot arrived in a message is past its window.
    [Test]
    public async Task ASnapshotInAMessage_SignedPastItsWindow_IsRefused()
    {
        await using var app = App();
        await Kept(app, "run.plang", TimeSpan.FromMinutes(6));

        var read = await Read(await File.ReadAllBytesAsync(Path.Combine(app.filesystem.root.Absolute, "run.plang")), app.actor.list.User.Context);

        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("Expired");
    }

    // A snapshot in a file whose signer named an end is held to it when the run would go on.
    [Test]
    public async Task ASnapshotInAFile_PastItsSignersEnd_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("saved", await Saved(app));
        var signed = await (await context.Action("signing.sign(Data=%saved%, Expires=\"PT3S\")")).Start(context);
        await signed.IsSuccess();
        await Put(app, "run.plang", await Plang(signed, context));
        var read = await (await context.Action("file.read(Path=\"run.plang\")")).Start(context);
        await read.IsSuccess();
        await (await Resume(read, context)).IsSuccess();

        while (DateTimeOffset.UtcNow <= signed.Signature!.Top.Expires!.Value) await Task.Delay(100);
        var result = await Resume(read, context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Expired");
    }

    // as plang writes the file, the signer's own lies under the app's send: a run read only past that end doesn't go on
    [Test]
    public async Task ASavedRunReadPastTheEndOfASignatureUnderTheSends_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("saved", await Saved(app));
        var signed = await (await context.Action("signing.sign(Data=%saved%, Expires=\"PT3S\")")).Start(context);
        await signed.IsSuccess();
        var file = await Plang(signed, context);
        // the app's word, the signer's over it, the send
        await Assert.That(global::PLang.Tests.Shared.WireLayers.Signatures(file)).IsEqualTo(3);
        await Put(app, "run.plang", file);
        while (DateTimeOffset.UtcNow <= signed.Signature!.Top.Expires!.Value) await Task.Delay(100);

        var read = await (await context.Action("file.read(Path=\"run.plang\")")).Start(context);
        var result = read.Success ? await Resume(read, context) : read;

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Expired");
    }

    // every one who signed the run is the app: another's over its own, sent by the app after, is no run of the app's
    [Test]
    public async Task ASavedRunAnotherSignedOver_SentByTheApp_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var saved = await Saved(app);
        await using var other = App(new Keys("other"));
        var theirs = other.actor.list.User.Context;
        // as it reaches the other app, where a step signs it and sends it back
        var got = await Read(await Plang(saved, context), theirs);
        await got.IsSuccess();
        await theirs.Variable.Set("got", got);
        var signed = await (await theirs.Action("signing.sign(Data=%got%)")).Start(theirs);
        await signed.IsSuccess();
        var file = await Plang(signed, theirs);
        // the app's own, with the run's word, the other's over it, the other's send
        await Assert.That(global::PLang.Tests.Shared.WireLayers.Signatures(file)).IsEqualTo(3);

        var read = await Read(file, context);

        await read.IsSuccess();
        await Assert.That((await Resume(read, context)).Error?.Key).IsEqualTo("SnapshotNotTheApps");
    }

    // ---- saved again, by whom it is still asked ----

    // run formal in context, which has to succeed
    private static async Task<global::app.data.@this> Did(global::app.actor.context.@this context, string formal)
    {
        var result = await (await context.Action(formal)).Start(context);
        await Assert.That(result.Success).IsTrue().Because($"{formal} → {result.Error?.Key}: {result.Error?.Message}");
        return result;
    }

    // run saved by a step to a file of that name, and read from it
    private static async Task<global::app.data.@this> Refiled(global::app.data.@this run, global::app.actor.context.@this context, string name)
    {
        await context.Variable.Set("refiled", run);
        await Did(context, $"file.save(Path=\"{name}\", Value=%refiled%)");
        return await Did(context, $"file.read(Path=\"{name}\")");
    }

    // run kept in a row of plang's store, and read back
    private static async Task<global::app.data.@this> Rowed(global::app.data.@this run, global::app.@this app)
    {
        var context = app.actor.list.User.Context;
        await (await app.store.Set("kept", "run", run)).IsSuccess();
        var rows = await app.store.GetAll<global::app.type.item.@this>("kept");
        return (await rows.Value())!.Items(context).Single();
    }

    [Test]
    public async Task ASavedRunReadFromItsFile_AndSavedToAnother_GoesOn()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var read = await Refiled(await Saved(app), context, "run.plang");

        var again = await Refiled(read, context, "other.plang");

        await Assert.That(await Saw(await Resume(again, context), "s1")).IsEqualTo("second");
    }

    // really gone on with: the step after the save runs, and sees the variable as the run held it
    [Test]
    public async Task ASavedRunEncrypted_ReadAndSavedToAnother_GoesOnAsItWas()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("run", await Saved(app));
        await Did(context, "file.save(Path=\"closed.plang\", Value=%run%, Encryption={})");
        var read = await Did(context, "file.read(Path=\"closed.plang\")");
        var again = await Refiled(read, context, "other.plang");
        await context.Variable.Set("note", "changed since");

        var result = await Resume(again, context);

        await Assert.That(await Saw(result, "s1")).IsEqualTo("second");
        await Assert.That(await Saw(result, "note")).IsEqualTo("original");
    }

    [Test]
    public async Task ASavedRunKeptInAStoreRow_GoesOn()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        var row = await Rowed(await Saved(app), app);

        await Assert.That(await Saw(await Resume(row, context), "s1")).IsEqualTo("second");
    }

    // sent out and back, kept, and gone on with later
    [Test]
    public async Task ARunThatCameBack_KeptInAStoreRow_GoesOn()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var back = await Read(await Plang(await Saved(app), context), context);
        await back.IsSuccess();

        var row = await Rowed(back, app);

        await Assert.That(await Saw(await Resume(row, context), "s1")).IsEqualTo("second");
    }

    // a goal that changes a run vouches for it by signing it; a save says nothing for it
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ARunAGoalChanged_GoesOnOnlyWhenAStepSignedIt(bool signed)
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("run", await Saved(app));
        await Did(context, "variable.set(Name=%run!note%, Value=\"mine\")");
        if (signed) await context.Variable.Set("run", await Did(context, "signing.sign(Data=%run%)"));

        var read = await Refiled(await context.Variable.Get("run"), context, "run.plang");
        var result = await Resume(read, context);

        if (signed) await Assert.That(await Saw(result, "s1")).IsEqualTo("second");
        else await NotTheApps(result);
    }

    // %got%: a run Eve wrote, nothing signed on it, inside a dict she signed. Her app has the same provider as this one,
    // by name, so her run would restore here; her key is another
    private static async Task FromEveInsideADict(global::app.@this app)
    {
        var context = app.actor.list.User.Context;
        await Holds(app);
        await using var eve = App(new Keys("test-identity"));
        var theirs = eve.actor.list.User.Context;
        await theirs.Variable.Set("run", await Saved(eve));
        await Did(theirs, "variable.set(Name=%run!note%, Value=\"hers\")");
        await Assert.That((await theirs.Variable.Get("run")).Signature).IsNull();
        await Did(theirs, "variable.set(Name=%holds%, Value={\"run\": %run%})");
        var signed = await Did(theirs, "signing.sign(Data=%holds%)");
        var got = await Read(await Plang(signed, theirs), context);
        await got.IsSuccess();
        await context.Variable.Set("got", got);
    }

    // refused as a run that isn't the app's: a failure for another reason would say nothing of whose it is
    private static async Task NotTheApps(global::app.data.@this result)
    {
        await Assert.That(result.Success).IsFalse().Because("it went on");
        await Assert.That(result.Error!.Key is "SnapshotNotTheApps" or "SnapshotUnsigned").IsTrue()
            .Because($"{result.Error.Key}: {result.Error.Message}");
    }

    [Test]
    public async Task AnUnsignedRunInsideWhatAnotherSigned_TakenOutAndSaved_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await FromEveInsideADict(app);
        await Did(context, "variable.set(Name=%out%, Value=%got.run%)");

        var read = await Refiled(await context.Variable.Get("out"), context, "run.plang");

        await NotTheApps(await Resume(read, context));
    }

    // a sign step vouches for what a goal made, never for what was taken out of another's
    [Test]
    public async Task AnUnsignedRunInsideWhatAnotherSigned_SignedByAStep_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await FromEveInsideADict(app);

        var signed = await Did(context, "signing.sign(Data=%got.run%)");

        await NotTheApps(await Resume(signed, context));
    }

    // a sign step refused for its word leaves the run as it was: an error handled doesn't make it go on by that word
    [Test]
    [Arguments("edited")]
    [Arguments("another's")]
    public async Task ARunASignStepWasRefusedOn_DoesNotGoOnByTheRefusedWord(string run)
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        if (run == "edited")
        {
            await context.Variable.Set("run", await Saved(app));
            await Did(context, "variable.set(Name=%run!note%, Value=\"mine\")");
        }
        else
        {
            await FromEveInsideADict(app);
            await Did(context, "variable.set(Name=%run%, Value=%got.run%)");
        }

        var refused = await (await context.Action("signing.sign(Data=%run%, Contract=[\"plang snapshot\"])")).Start(context);
        await Assert.That(refused.Error?.Key).IsEqualTo("ContractReserved").Because(refused.Error?.Message ?? "it was signed");

        await NotTheApps(await Resume(await context.Variable.Get("run"), context));
    }

    // a run is saved by itself: inside a dict, nothing on it says who sent it, though the file is the app's own
    [Test]
    public async Task ARunTakenOutOfADictInTheAppsOwnFile_IsRefused_AndSaysItHasToComeByItself()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("run", await Saved(app));
        await Did(context, "variable.set(Name=%job%, Value={\"run\": %run%})");
        var read = await Refiled(await context.Variable.Get("job"), context, "job.plang");
        await context.Variable.Set("job", read);
        await Did(context, "variable.set(Name=%out%, Value=%job.run%)");

        var result = await Resume(await context.Variable.Get("out"), context);

        // only a file's outermost value holds a signature, so what is taken out has none
        await Assert.That(result.Error?.Key).IsEqualTo("SnapshotUnsigned").Because(result.Error?.Message ?? "it went on");
        await Assert.That(result.Error!.Message).Contains("by itself");
        await Assert.That(result.Error.Message).Contains("%out%");
    }

    // The run an error holds, changed by a step and signed: the changed one goes on. The first run divides by 0 and
    // fails; only one that goes on with 2 writes seen-2
    [Test]
    public async Task AnErrorsRun_EditedAndSigned_GoesOnAsEdited()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var goal = new Goal(app.type.list) { Name = "G", Path = global::app.type.item.path.@this.Resolve("/G.goal", context) };
        foreach (var (index, line) in new[] { "variable.set(Name=%x%, Value=0)",
            "math.divide(A=10, B=%x%); on.error(Recovery=[variable.set(Name=%cb%, Value=%!error.callback%), "
            + "variable.set(Name=%cb.app.actor.list.user.context.variable.row.x%, Value=2), signing.sign(Data=%cb%), "
            + "variable.set(Name=%signed%, Value=%!data%), callback.start(Callback=%signed%)])",
            "file.save(Path=\"seen-%x%.txt\", Value=%x%)" }.Index())
        {
            var step = new Step(app.type.list) { Goal = goal, List = goal.Step, Index = index, Text = line };
            var code = await new global::app.goal.step.action.formal.Reader(step, app.module).Read(line, context);
            await code.IsSuccess();
            foreach (var action in ((global::app.goal.step.action.list.@this)code.Peek()).Items()) step.Code.Add(action);
            step.Code.Attach();
            goal.Step.Add(step);
        }
        app.goal.list.Add(goal);

        var result = await goal.Start(context);

        await Assert.That(System.IO.File.Exists(Path.Combine(app.filesystem.root.Absolute, "seen-2.txt"))).IsTrue()
            .Because($"{result.Error?.Key}: {result.Error?.Message}");
    }

    [Test]
    public async Task AnothersRun_SavedByTheApp_IsRefused_AndStillSaysWhoSignedIt()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await Holds(app);
        await using var carol = App(new Keys("carol"));
        var theirs = carol.actor.list.User.Context;
        var saved = await Saved(carol);
        var carols = saved.Signature!.First.Identity.PublicKey;
        var got = await Read(await Plang(saved, theirs), context);
        await got.IsSuccess();

        var read = await Refiled(got, context, "run.plang");

        await Assert.That((await Resume(read, context)).Error?.Key).IsEqualTo("SnapshotNotTheApps");
        await Assert.That(read.Signature!.First.Identity.PublicKey).IsEqualTo(carols);
    }

    // saving it again gives it no new end
    [Test]
    public async Task ASavedRunPastItsSignersEnd_SavedAgain_IsStillExpired()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("run", await Saved(app));
        var signed = await Did(context, "signing.sign(Data=%run%, Expires=\"PT3S\")");
        var read = await Refiled(signed, context, "run.plang");
        while (DateTimeOffset.UtcNow <= signed.Signature!.Top.Expires!.Value) await Task.Delay(100);

        await context.Variable.Set("refiled", read);
        await Did(context, "file.save(Path=\"other.plang\", Value=%refiled%)");

        // said where the file is read, or where the run would go on
        var again = await (await context.Action("file.read(Path=\"other.plang\")")).Start(context);
        var result = again.Success ? await Resume(again, context) : again;
        await Assert.That(result.Error?.Key).IsEqualTo("Expired");
    }

    // A snapshot signed with an end, read while it was good and held past it: its end is asked when the run would go on.
    [Test]
    public async Task ASnapshotHeldPastItsSignaturesEnd_IsRefused()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("saved", await Saved(app));
        var signed = await (await context.Action("signing.sign(Data=%saved%, Expires=\"PT3S\")")).Start(context);
        await signed.IsSuccess();
        var read = await Read(await Plang(signed, context), context);
        await read.IsSuccess();
        await (await Resume(read, context)).IsSuccess();

        while (DateTimeOffset.UtcNow <= read.Signature!.Top.Expires!.Value) await Task.Delay(100);
        var result = await Resume(read, context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Expired");
        await Assert.That(result.Error.Status.Code).IsEqualTo(403);
    }

    // Every snapshot the app takes is born signed by its own identity — an ask's pending state and an error's callback
    // too, before anything carries it.
    [Test]
    public async Task ASnapshotTheAppTakes_IsSigned()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        var taken = await app.Snapshot(context);

        await taken.IsSuccess();
        await Assert.That(taken.Signature).IsNotNull();
    }

    // A value signed in the store's view, written to a .plang file and read back, is checked at its first open in the
    // view it is read in (Out: its type names none). Its signature covers its Store bytes; where its Out bytes differ (a
    // sensitive leaf the store keeps and Out masks) the hash doesn't match: refused.
    [Test]
    public async Task AValueSignedInStore_ReadInOut_IsRefused_WhereItsOutBytesDiffer()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var secret = new global::app.type.item.sensitive.@this("the-secret", app.type.list[typeof(global::app.type.item.sensitive.@this)]);
        var login = new global::app.data.@this("login", new Dictionary<string, object?> { ["password"] = secret }, context: context);
        var file = await (await (await context.App.Identity()).Sign(login, global::app.View.Store, null, null, context)).AsSigned();

        var read = await Read(file, context);
        await read.Value();

        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    // ... and where its bytes are the same in both views (a plain value: no name is hashed), it is accepted
    [Test]
    public async Task AValueSignedInStore_ReadInOut_IsAccepted_WhereItsBytesAreTheSame()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        var file = await Plang(await Signed(context, store: true), context);

        var read = await Read(file, context);

        await read.IsSuccess();
        await Assert.That(read.Signature).IsNotNull();
        await Assert.That((await read.Value())?.ToString()).IsEqualTo("hello");
    }

    [Test]
    public async Task ASensitiveLeaf_ComesBackNull()
    {
        await using var src = App();
        var context = src.actor.list.User.Context;
        var secret = new global::app.type.item.sensitive.@this("the-secret", src.type.list[typeof(global::app.type.item.sensitive.@this)]);
        await context.Variable.Set("login", new global::app.data.@this("login",
            new Dictionary<string, object?> { ["user"] = "ingi", ["password"] = secret }, context: context));
        var text = await src.Snapshot(context).Saved().Text(context);
        await Assert.That(text).DoesNotContain("the-secret");

        await using var dst = App();
        var into = dst.actor.list.User.Context;
        await dst.Restore(await into.Snapshot(text), into);

        await Assert.That(await into.Variable.GetValue("login.user")).IsEqualTo("ingi");
        await Assert.That(await into.Variable.GetValue("login.password")).IsNull();
    }

    // A Data signed for the store (store: true) or for the wire, by the app's identity.
    // Signed by the identity itself, as C# that knows its view signs: the view handed whole.
    private static async Task<global::app.data.@this> Signed(global::app.actor.context.@this context, bool store)
        => await (await context.App.Identity()).Sign(context.Ok("hello"),
            store ? global::app.View.Store : global::app.View.Out, null, null, context);

    // An identity provider holding one keypair of its own, its default and only listed identity. Archived, the keypair
    // is held no more as the app's: the app signs as a new default, and the provider lists only that one (archived
    // identities are never listed, nor ever the default).
    // An identity provider holding one keypair of its own, its default and only listed identity.
    private sealed class Keys(string name) : PLang.Tests.Shared.OneIdentity(name)
    {
        public Keys Archived() => new(Name + "-archived");
    }
}
