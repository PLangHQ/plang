namespace PLang.Tests.App.Modules.variable;

/// <summary>What plang says about a value comes first (<c>%order!path%</c>); the value's properties, which came with it
/// from whoever sent it, answer only a name plang has nothing for. A name plang answers can't be set, and a property a
/// step sets is kept, and is a change.</summary>
public class PlangAnswersFirstTests : schema.SchemaFixture
{
    private const string Claimed = "bobs-claim";

    private static string Read(string path = "order.plang")
        => $"file.read(Path=\"{path}\"); variable.set(Name=%order%, Value=%!data%)";

    private async Task<global::app.data.@this> Asked(string path)
        => await new global::app.type.item.variable.@this(path, App.type.list).Start(Ctx);

    private async Task<global::app.data.@this> Set(string path, object value)
        => await new global::app.type.item.variable.@this(path, App.type.list).Set(value, Ctx);

    // {total: 5} carrying a property under each of `names`, signed by this app
    private async Task<byte[]> Claiming(params string[] names)
    {
        var order = Ctx.Ok(new Dictionary<string, object?> { ["total"] = 5L }).Copy("order");
        foreach (var name in names) order.Properties[name] = Claimed;
        order.Properties["cost"] = 7L;
        using var bytes = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(bytes, order, Ctx, global::app.View.Out)).IsSuccess();
        return bytes.ToArray();
    }

    private Task Written(string name, byte[] bytes) => System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(Dir, name), bytes);

    private Task Saved() => Succeeds("variable.set(Name=%o%, Value={\"total\": 5})", "file.save(Path=\"order.plang\", Value=%o%)");

    // ── 1: a file ──

    [Test]
    [Arguments("path")]
    [Arguments("type")]
    [Arguments("success")]
    [Arguments("name")]
    [Arguments("size")]
    [Arguments("kind")]
    public async Task ASendersPropertyOnAFile_NeverAnswersForPlang_BeforeAUseOrAfter(string name)
    {
        await Written("order.plang", await Claiming("path", "type", "success", "name", "size", "kind"));
        await Succeeds(Read());

        await Assert.That(await Text($"order!{name}")).IsNotEqualTo(Claimed);
        await Assert.That(await Text("order.total")).IsEqualTo("5");
        await Assert.That((await Ctx.Variable.Get("order")).Properties.ContainsKey(name)).IsTrue();

        var after = await Asked($"order!{name}");
        await Assert.That(after.Success).IsTrue().Because(Why(after));
        await Assert.That(await Text($"order!{name}")).IsNotEqualTo(Claimed);
        // the names plang has nothing for are the sender's, as before
        await Assert.That(await Text("order!cost")).IsEqualTo("7");
    }

    [Test]
    public async Task ThePathOfAFile_IsWhereItIs_BeforeAUseAndAfter()
    {
        await Written("order.plang", await Claiming("path"));
        await Succeeds(Read());

        await Assert.That(await Text("order!path")).Contains("order.plang");
        await Assert.That(await Text("order.total")).IsEqualTo("5");
        await Assert.That(await Text("order!path")).Contains("order.plang");
    }

    // ── 2: a message ──

    [Test]
    [Arguments("type")]
    [Arguments("success")]
    [Arguments("name")]
    public async Task ASendersPropertyOnAMessage_NeverAnswersForPlang(string name)
    {
        var arrived = await App.type.list.Plang.Decode(await Claiming("type", "success", "name"), Ctx, global::app.View.Out, "order");
        await arrived.IsSuccess();
        await Ctx.Variable.Set("order", arrived);
        await Assert.That((await Ctx.Variable.Get("order")).Properties.ContainsKey(name)).IsTrue();

        await Assert.That(await Text($"order!{name}")).IsNotEqualTo(Claimed);
        await Assert.That(await Text("order.total")).IsEqualTo("5");
        await Assert.That(await Text($"order!{name}")).IsNotEqualTo(Claimed);
    }

    // ── 3: every member of Data ──

    [Test]
    public async Task EveryMemberOfDataThatHoldsSomething_AnswersBeforeAPropertyOfItsName()
    {
        await Succeeds("variable.set(Name=%order%, Value={\"total\": 5})");
        var order = await Ctx.Variable.Get("order");
        var members = typeof(global::app.data.@this).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(member => member.GetIndexParameters().Length == 0).ToArray();
        await Assert.That(members.Length).IsGreaterThan(10);
        foreach (var member in members) order.Properties[member.Name] = Claimed;

        var wrong = new List<string>();
        var holding = 0;
        foreach (var member in members)
        {
            var held = member.GetValue(order);
            if (held is null or global::app.type.item.@this { IsNull: true }) continue;
            holding++;
            var answer = await Asked($"order!{member.Name}");
            if (!answer.Success || await answer.Value() is { } value && value.ToString() == Claimed) wrong.Add(member.Name);
        }

        await Assert.That(string.Join(", ", wrong)).IsEqualTo("");
        await Assert.That(holding).IsGreaterThan(5);
    }

    // a value inside another has a parent, and a property of that name stands in for nothing
    [Test]
    public async Task ThePropertyParent_OnAValueInsideAnother_StopsNothing()
    {
        await Succeeds("variable.set(Name=%order%, Value={\"total\": 5})");
        var order = await Ctx.Variable.Get("order");
        var total = new Data("total", 5L, parent: order);
        total.Properties["parent"] = Claimed;

        await Assert.That(ReferenceEquals(await total.Get("!parent"), order)).IsTrue();
    }

    // ── 4: a raw answer isn't opened ──

    [Test]
    public async Task TheCostOfARawAnswerThatDoesntParse_IsRead_AndTheAnswerIsntOpened()
    {
        var answer = Ctx.Ok(new global::app.type.item.source("{\"total\": ", App.type.list[new global::app.type.@this("item", "json"), Ctx])).Copy("answer");
        answer.Properties["cost"] = 7L;
        await Ctx.Variable.Set("answer", answer);
        var raw = (await Ctx.Variable.Get("answer")).Peek();
        await Assert.That(raw).IsTypeOf<global::app.type.item.source>();

        await Assert.That(await Text("answer!cost")).IsEqualTo("7");

        var held = await Ctx.Variable.Get("answer");
        await Assert.That(ReferenceEquals(held.Peek(), raw)).IsTrue();
        await Assert.That(held.Success).IsTrue();
    }

    // a raw value whose type has the fact is opened for it, whatever came with it
    [Test]
    public async Task TheKeyOfARawDict_IsItsFirstKey_BeforeAUseAndAfter()
    {
        var raw = App.type.list["dict"].Make("{\"name\":\"Ada\",\"age\":36}", App.type.list.Plang, global::app.View.Out);
        var person = new Data("person", raw, context: Ctx);
        person.Properties["key"] = Claimed;
        person.Properties["cost"] = 7L;
        await Ctx.Variable.Set("person", person);
        await Assert.That(await Text("person!cost")).IsEqualTo("7");
        await Assert.That((await Ctx.Variable.Get("person")).Peek()).IsAssignableTo<global::app.type.item.source>();

        await Assert.That(await Text("person!key")).IsEqualTo("name");
        await Assert.That(await Text("person.age")).IsEqualTo("36");
        await Assert.That(await Text("person!key")).IsEqualTo("name");
    }

    // one whose type doesn't tell is opened when nothing that came with it has the name
    [Test]
    public async Task TheKeyOfARawJson_IsAskedOfItsContent()
    {
        await Ctx.Variable.Set("person", new global::app.type.item.source("{\"name\":\"Ada\"}", App.type.list[new global::app.type.@this("item", "json"), Ctx]));

        await Assert.That(await Text("person!key")).IsEqualTo("name");
    }

    // ── a fact that needs the asker is waited for ──

    [Test]
    public async Task TheSizeOfAFile_IsItsSize_BeforeAUseAndAfter()
    {
        await Written("order.plang", await Claiming("size"));
        var bytes = new System.IO.FileInfo(System.IO.Path.Combine(Dir, "order.plang")).Length;
        await Succeeds(Read());

        async Task IsIts()
        {
            var size = await (await Asked("order!size")).Value();
            await Assert.That(size).IsAssignableTo<global::app.type.item.size.@this>();
            await Assert.That(size!.ToString()).IsEqualTo(global::app.type.item.size.@this.Create(bytes, Ctx).ToString());
        }
        await IsIts();
        await Assert.That(await Text("order.total")).IsEqualTo("5");
        await IsIts();
    }

    [Test]
    public async Task TheContentOfAFile_IsItsBytes()
    {
        await Saved();
        await Succeeds(Read());

        await Assert.That(await (await Asked("order!content")).Value()).IsAssignableTo<global::app.type.item.binary.@this>();
    }

    // why a fact can't be had is the answer, never what came with the value
    [Test]
    public async Task TheContentOfAFileThatIsntThere_IsTheError()
    {
        var gone = Ctx.Ok(new global::app.type.item.file.@this(global::app.type.item.path.@this.Resolve("gone.txt", Ctx), Ctx)).Copy("gone");
        gone.Properties["content"] = Claimed;
        await Ctx.Variable.Set("gone", gone);

        var content = await Asked("gone!content");

        await Assert.That(content.Success).IsFalse();
        await Assert.That((await Ctx.Variable.Get("gone")).Success).IsTrue();
    }

    // ── 6: a name plang answers isn't written ──

    [Test]
    [Arguments("path")]
    [Arguments("Path")]
    [Arguments("type")]
    [Arguments("success")]
    [Arguments("name")]
    [Arguments("size")]
    [Arguments("kind")]
    [Arguments("signature")]
    public async Task ANamePlangAnswers_CantBeSet(string name)
    {
        await Saved();
        await Succeeds(Read());

        var refused = await Run($"variable.set(Name=%order!{name}%, Value=\"{Claimed}\")");

        await Assert.That(refused.Error?.Key).IsEqualTo("VariableNotWritable").Because(Why(refused));
        await Assert.That(refused.Error!.Message).Contains(name);
        await Assert.That((await Ctx.Variable.Get("order")).Properties.ContainsKey(name)).IsFalse();
    }

    // ── 9: a property on a text goes with it ──

    [Test]
    [Arguments("\"Ingi\"")]
    [Arguments("80")]
    public async Task APropertyOnAValueThatHasNoPlaceForIt_IsKept_CopiedAndInAList(string value)
    {
        await Succeeds($"variable.set(Name=%name%, Value={value})", "variable.set(Name=%name.lang%, Value=\"is\")");
        await Assert.That(await Text("name.lang")).IsEqualTo("is");
        await Assert.That(await Text("name")).IsEqualTo(value.Trim('"'));

        await Succeeds("variable.set(Name=%again%, Value=%name%)", "variable.set(Name=%names%, Value=[])",
            "list.add(ListName=%names%, Value=%name%)");

        await Assert.That(await Text("again.lang")).IsEqualTo("is");
        await Assert.That(await Text("names[0].lang")).IsEqualTo("is");
    }

    // what a program adds to one variable never reaches another holding the same value
    [Test]
    [Arguments("order.note")]
    [Arguments("order!note")]
    public async Task APropertySetOnOneVariable_IsNotTheOthers(string property)
    {
        await Written("order.plang", await Claiming());
        await Succeeds(Read(), "variable.set(Name=%again%, Value=%order%)");
        await Assert.That(await Text("again!cost")).IsNull();
        await Assert.That(await Text("again.total")).IsEqualTo("5");
        await Assert.That(await Text("again!cost")).IsEqualTo("7");

        await Succeeds($"variable.set(Name=%{property}%, Value=\"mine\")");

        await Assert.That(await Text(property)).IsEqualTo("mine");
        await Assert.That(await Text("order!cost")).IsEqualTo("7");
        await Assert.That((await Asked(property.Replace("order", "again"))).IsInitialized).IsFalse();
    }

    // ── 10: a note is a change ──

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ANoteOnAFileJustRead_NamesNobody_UsedAfterOrNot(bool used)
    {
        await Saved();
        await Succeeds(Read(), "variable.set(Name=%order!note%, Value=\"checked\")");
        if (used) await Assert.That(await Text("order.total")).IsEqualTo("5");

        await Assert.That(await Text("order!signature")).IsNull();
        await Assert.That(await Text("order!note")).IsEqualTo("checked");
    }

    // the write opens the value; one that can't be opened is the write's error, and the variable is as it was
    [Test]
    public async Task ANoteOnAValueThatCantBeOpened_IsTheWritesError()
    {
        await Ctx.Variable.Set("broken", new global::app.type.item.source("{\"total\": ", App.type.list[new global::app.type.@this("item", "json"), Ctx]));

        var refused = await Set("broken!note", "checked");

        await Assert.That(refused.Success).IsFalse();
        var broken = await Ctx.Variable.Get("broken");
        await Assert.That(broken.Success).IsTrue();
        await Assert.That(broken.Properties.ContainsKey("note")).IsFalse();
    }

    // ── 11: at once ──

    // a note written while a write into the value makes the variable's binding again
    [Test]
    public async Task ANoteSetBesideAMemberWrite_IsThere()
    {
        var lost = 0;
        for (var round = 0; round < 1500; round++)
        {
            await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
            using var ready = new System.Threading.Barrier(2);
            Task Writes(string path, object value) => Task.Factory.StartNew(async () =>
            {
                ready.SignalAndWait();
                await (await Set(path, value)).IsSuccess();
            }, System.Threading.CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();
            await Task.WhenAll(Writes("order.total", 9L), Writes("order!note", "x"));
            if (await Text("order!note") != "x" || await Text("order.total") != "9") lost++;
        }

        await Assert.That(lost).IsEqualTo(0);
    }

    // what a task writes to its caller's variable is the task's, a note on it too
    [Test]
    [Arguments("[1]", "list.add(ListName=%x%, Value=2)", "x.count", "1")]
    [Arguments("{\"total\": 5}", "variable.set(Name=%x.total%, Value=9)", "x.total", "5")]
    [Arguments("\"Ingi\"", "variable.set(Name=%x.lang%, Value=\"is\")", "x.lang", null)]
    [Arguments("[3, 1]", "list.remove(ListName=%x%, Value=3)", "x[0]", "3")]
    [Arguments("[3, 1]", "variable.set(Name=%other%, Value=1)", "x[0]", "3")]
    public async Task ANoteATaskSets_OnItsCallersVariable_WrittenIntoOrNot_IsntTheCallers(string value, string write, string path, string? kept)
    {
        await Goal("Writes", write, "variable.set(Name=%x!note%, Value=\"x\")",
            "variable.set(Name=%seen%, Value=%x!note%)", "file.save(Path=\"seen.txt\", Value=%seen%)");
        await Succeeds($"variable.set(Name=%x%, Value={value})", "goal.call(Name=\"Writes\", Parallel=true); variable.set(Name=%task%, Value=%!data%)",
            "task.wait(Task=%task%)");

        await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(Dir, "seen.txt"))).IsEqualTo("x");
        await Assert.That(await Text(path)).IsEqualTo(kept);
        await Assert.That(await Text("x!note")).IsNull();
    }

    // raw content whose first read lets another step run before it ends
    private sealed class Slow(string raw, global::app.type.@this type, System.Func<Task> meanwhile) : global::app.type.item.source(raw, type)
    {
        private int _reads;
        public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
        {
            if (System.Threading.Interlocked.Increment(ref _reads) == 1) await meanwhile();
            return await base.Value(data);
        }
    }

    // a write that read the content late puts nothing back of what a write meanwhile changed
    [Test]
    public async Task ARefusedWriteThatReadLate_DoesntPutBackTheSignatureANoteDropped()
    {
        await Succeeds("variable.set(Name=%o%, Value={\"total\": 5})", "signing.sign(Data=%o%);variable.set(Name=%signed%, Value=%!data%)");
        var signature = (await Ctx.Variable.Get("signed")).Signature;
        await Assert.That(signature).IsNotNull();
        var raw = new Slow("{\"total\": 5}", App.type.list[new global::app.type.@this("item", "json"), Ctx],
            async () => await (await Set("order!note", "x")).IsSuccess());
        await Ctx.Variable.Set("order", new global::app.data.@this("order", raw, context: Ctx) { Signature = signature });
        await Assert.That((await Ctx.Variable.Get("order")).Signature).IsNotNull();

        await Assert.That((await Set("order!type", "x")).Error?.Key).IsEqualTo("VariableNotWritable");

        await Assert.That(await Text("order!note")).IsEqualTo("x");
        await Assert.That((await Ctx.Variable.Get("order")).Signature).IsNull();
    }

    [Test]
    [Arguments("name.", "variable.set(Name=%name%, Value=\"Ingi\")")]
    [Arguments("name!", "variable.set(Name=%name%, Value=\"Ingi\")")]
    [Arguments("name.", "file.read(Path=\"name.txt\"); variable.set(Name=%name%, Value=%!data%)")]
    [Arguments("name!", "file.read(Path=\"name.txt\"); variable.set(Name=%name%, Value=%!data%)")]
    public async Task PropertiesSetAtOnceOnAText_AreAllThere(string at, string set)
    {
        await Written("name.txt", "Ingi"u8.ToArray());
        const int Writers = 8;
        var lost = 0;
        for (var round = 0; round < 400; round++)
        {
            await Succeeds(set);
            using var ready = new System.Threading.Barrier(Writers);
            var writers = Enumerable.Range(0, Writers).Select(i => Task.Factory.StartNew(async () =>
            {
                ready.SignalAndWait();
                await (await Set($"{at}n{i}", "is")).IsSuccess();
            }, System.Threading.CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap()).ToArray();
            await Task.WhenAll(writers);
            for (var i = 0; i < Writers; i++) if (await Text($"{at}n{i}") != "is") lost++;
        }

        await Assert.That(lost).IsEqualTo(0);
    }
}
