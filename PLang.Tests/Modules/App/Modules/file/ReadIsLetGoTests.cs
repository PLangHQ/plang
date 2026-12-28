using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;
using json = global::app.type.item.kind.json.source;
using source = global::app.type.item.source;
using Item = global::app.type.item.@this;

namespace PLang.Tests.App.Modules.file_;

/// <summary>
/// What was read is let go when no variable, no step and no other value holds it: the parse of a json content and what a
/// write opened are held by the content alone, never by the context that asked. Counted with weak references: of twenty
/// contents read into one variable, the last is the one that may be alive.
/// </summary>
public class ReadIsLetGoTests : variable.NeverSetFixture
{
    private const int Rounds = 20;
    private const string Json = """[{"id": 1, "name": "a"}, {"id": 2, "name": "b"}]""";
    private const string Watch = "output.write(Data=%orders%)";

    // The output, which keeps only a weak reference to each json content a value written to it is, or came from.
    private sealed class Watching : global::app.channel.@this
    {
        private readonly global::app.actor.context.@this _context;
        public System.Collections.Concurrent.ConcurrentBag<System.WeakReference> Content { get; } = new();

        // the first write waits for this, when it is set
        public TaskCompletionSource? Gate { get; init; }
        private int _written;

        public Watching(global::app.actor.context.@this context) : base(context.Actor.Channel)
        { _context = context; Name = "output"; Direction = global::app.channel.ChannelDirection.Output; }

        public override async Task<Data> Write(Data data, CancellationToken ct = default)
        {
            Take((await data.Settle(global::app.View.Out)).Peek());
            if (Gate != null && Interlocked.Increment(ref _written) == 1) await Gate.Task;
            return _context.Ok();
        }

        private void Take(Item value)
        {
            if (value is json) Content.Add(new System.WeakReference(value));
            foreach (var prior in value.history.list) Take(prior);
        }

        public override Task<Data> Read(CancellationToken ct = default) => Task.FromResult(_context.Ok((object?)null));
        public override Task<Data> Ask(global::app.module.output.ask action, CancellationToken ct = default) => Task.FromResult(_context.Ok((object?)null));
    }

    private Watching Watched(TaskCompletionSource? gate = null)
    {
        var watching = new Watching(Ctx) { Gate = gate };
        App.actor.list.User.Channel.Register(watching);
        return watching;
    }

    private void Orders(string name = "orders.json") => System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, name), Json);

    // the steps run as one goal, so many times, in the one context
    private async Task Repeat(int times, params string[] steps)
    {
        var goal = await Goal("Start", steps);
        for (var i = 0; i < times; i++)
        {
            var ran = await goal.Start(Ctx);
            await Assert.That(ran.Success).IsTrue().Because(Why(ran));
        }
    }

    private static async Task<int> Alive(System.Collections.Generic.IReadOnlyCollection<System.WeakReference> all, int most)
    {
        // counted on a stack of its own: a test goes on right where the last task ended, on top of what that task still holds
        await Task.Yield();
        for (var i = 0; i < 10 && all.Count(one => one.IsAlive) > most; i++)
        {
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
        }
        return all.Count(one => one.IsAlive);
    }

    private static async Task OnlyTheLast(Watching watching)
    {
        await Assert.That(watching.Content.Count).IsGreaterThanOrEqualTo(Rounds).Because("each round's content was seen");
        await Assert.That(await Alive(watching.Content, 1)).IsLessThanOrEqualTo(1);
    }

    // ── 1, 2, 5: a file ──

    [Test]
    [Arguments("variable.set(Name=%id%, Value=%orders[0].id%)")]                                       // a field read
    [Arguments("condition.if(Left=%orders%) { variable.set(Name=%any%, Value=true) }")]                 // asked whether it is empty
    [Arguments("condition.if(Left=%orders%, Operator=\"==\", Right=%other%) { variable.set(Name=%same%, Value=true) }")]
    [Arguments("variable.set(Name=%id%, Value=%orders[0].id%); file.save(Path=\"copy.json\", Value=%orders%)")]
    [Arguments("variable.set(Name=%id%, Value=%orders[0].id%); file.save(Path=\"copy.txt\", Value=\"%orders%\")")]
    public async Task AFile_ReadAgainAndAgain_IsLetGo(string look)
    {
        Orders();
        Orders("other.json");
        var watching = Watched();

        await Repeat(Rounds, "file.read(Path=\"other.json\"); variable.set(Name=%other%, Value=%!data%)",
            "file.read(Path=\"orders.json\"); variable.set(Name=%orders%, Value=%!data%)", look, Watch);

        await OnlyTheLast(watching);
    }

    // ── 3: a goal called, and tasks side by side (a guard: a task's context ends with it, and its tables hold nothing) ──

    [Test]
    [Arguments("")]
    [Arguments(", Parallel={cpu: 4}")]
    public async Task AFile_ReadInACalledGoal_IsLetGo(string parallel)
    {
        Orders();
        var watching = Watched();
        await Goal("Look", "file.read(Path=\"orders.json\"); variable.set(Name=%orders%, Value=%!data%)",
            "variable.set(Name=%id%, Value=%orders[0].id%)", Watch);
        string loop = $"loop.foreach(Collection=%rounds%, Item=%round%{parallel}); goal.call(Name=\"Look\")";

        await Repeat(1, [$"list.range(From=1, To={Rounds}); variable.set(Name=%rounds%, Value=%!data%)",
            .. parallel == "" ? new[] { loop } : [loop + "; variable.set(Name=%task%, Value=%!data%)", "task.wait(Task=%task%)"]]);

        await OnlyTheLast(watching);
    }

    // an item of a loop side by side that has ended well leaves nothing behind while another still runs: neither the content
    // it read nor the variables it set, a field of it among them. The item still running holds its own
    [Test]
    [Arguments("")]
    [Arguments("; goal.return(Data=%orders%)")]
    public async Task AnItemThatHasEnded_IsLetGo_WhileTheLoopGoesOn(string end)
    {
        Orders();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var watching = Watched(gate);
        await Repeat(1, $"list.range(From=1, To={Rounds}); variable.set(Name=%rounds%, Value=%!data%)",
            "loop.foreach(Collection=%rounds%, Item=%round%, Parallel={cpu: 4}); file.read(Path=\"orders.json\"); "
            + "variable.set(Name=%orders%, Value=%!data%); variable.set(Name=%c%, Value=%orders.count%); " + Watch + end);

        try
        {
            // the loop's task and the item that waits are the two still running
            for (var i = 0; i < 400 && (watching.Content.Count < Rounds || Ctx.Actor.Task.list.Count() > 2); i++) await Task.Delay(25);
            await Assert.That(Ctx.Actor.Task.list.Count()).IsEqualTo(2);

            await OnlyTheLast(watching);
        }
        finally { gate.SetResult(); }
        await Ctx.Actor.Task.Wait();
    }

    // ── 4: an address, and a value set as json ──

    [Test]
    [Arguments("http.request(Url=\"{url}\", Unsigned=true)")]
    [Arguments("file.read(Path=\"{url}\")")]
    public async Task AnAnswerFromAnAddress_IsLetGo(string ask)
    {
        using var server = new HttpTestServer();
        var url = server.MapStoredBody(System.Text.Encoding.UTF8.GetBytes(Json), "application/json");
        App.TestIdentity();
        await App.Give(global::app.type.item.path.@this.Resolve(url, Ctx), global::app.type.item.path.verb.read);
        var watching = Watched();

        await Repeat(Rounds, $"{ask.Replace("{url}", url)}; variable.set(Name=%orders%, Value=%!data%)",
            "condition.if(Left=%orders%) { variable.set(Name=%any%, Value=true) }",
            "variable.set(Name=%id%, Value=%orders[0].id%)", Watch);

        await OnlyTheLast(watching);
    }

    [Test]
    public async Task AValueSetAsJson_IsLetGo()
    {
        var watching = Watched();
        await Ctx.Variable.Set("text", Json);

        await Repeat(Rounds, "variable.set(Name=%orders%, Value=%text%, Type={name: \"item\", kind: \"json\"})",
            "variable.set(Name=%id%, Value=%orders[0].id%)", Watch);

        await OnlyTheLast(watching);
    }

    // ── 6: opened for a write that never comes ──

    // a value whose characters nobody has read, of `type`: a dict's are json
    private source Unread(string characters, string type)
        => new(characters, App.type.list[type], format: type == "dict" ? App.type.list["item"].kind["json"] : null);

    private async Task<System.WeakReference[]> Each(System.Func<Task<System.WeakReference>> round)
    {
        var all = new System.WeakReference[Rounds];
        for (var i = 0; i < Rounds; i++) all[i] = await round();
        return all;
    }

    [Test]
    public async Task OpenedForAWriteThatIsCancelled_IsLetGo()
    {
        var channel = new global::app.channel.type.stream.@this(App.actor.list.User.Channel, "cancelled", new System.IO.MemoryStream(),
            global::app.channel.ChannelDirection.Output, ownsStream: true) { Mime = "application/json" };
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();

        var all = await Each(async () =>
        {
            var value = Unread("""{"id": 1}""", "dict");
            await Assert.That(async () => await channel.Write(new Data("order", value, context: Ctx), cancel.Token))
                .Throws<System.OperationCanceledException>();
            return new System.WeakReference(value);
        });

        await Assert.That(await Alive(all, 0)).IsEqualTo(0);
    }

    // bytes nobody has read land in a file as they are: opened, and never asked to write themselves
    [Test]
    public async Task BytesSavedToAFile_AreLetGo()
    {
        var path = (global::app.type.item.path.file.@this)global::app.type.item.path.@this.Resolve("a.bin", Ctx);

        var all = await Each(async () =>
        {
            var value = Unread("aGVsbG8=", "binary");
            await (await new global::app.channel.type.file.@this(path, Ctx).Write(new Data("bytes", value, context: Ctx))).IsSuccess();
            return new System.WeakReference(value);
        });

        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "a.bin"))).IsEqualTo("hello");
        await Assert.That(await Alive(all, 0)).IsEqualTo(0);
    }

    // opened by two contexts, neither of which writes: what the second read must not hold what the first one did
    [Test]
    public async Task OpenedInTwoContextsForNoWrite_IsLetGo()
    {
        var all = new System.Collections.Generic.List<System.WeakReference>();
        for (var i = 0; i < Rounds; i++) all.AddRange(await OpenedTwice());

        await Assert.That(all.Count).IsEqualTo(2 * Rounds).Because("each context opened its own");
        await Assert.That(await Alive(all, 0)).IsEqualTo(0);
    }

    // what each context opened, off a value nothing holds afterwards
    private async Task<System.WeakReference[]> OpenedTwice()
    {
        var value = Unread("""{"id": 1}""", "dict");
        await Assert.That(await value.Open(Ctx)).IsNull();
        await Assert.That(await value.Open(App.actor.list.System.Context)).IsNull();
        return Table<Item>(typeof(source), "_read", value).Select(one => new System.WeakReference(one.Value)).ToArray();
    }

    // the table a source keeps what it opened in, one entry for each context
    private static System.Runtime.CompilerServices.ConditionalWeakTable<global::app.actor.context.@this, T> Table<T>(
        System.Type type, string name, source value) where T : class
        => (System.Runtime.CompilerServices.ConditionalWeakTable<global::app.actor.context.@this, T>)type
            .GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(value)!;

    // guard: what a write opened is there when the write comes, whatever the collector did in between
    [Test]
    public async Task OpenedForAWrite_IsThereWhenTheWriteComes()
    {
        var value = Unread("""{"id": 1}""", "dict");
        await Assert.That(await value.Open(Ctx)).IsNull();
        for (var i = 0; i < 3; i++) { System.GC.Collect(); System.GC.WaitForPendingFinalizers(); }

        using var stream = new System.IO.MemoryStream();
        await using (var utf8 = new System.Text.Json.Utf8JsonWriter(stream))
            await value.Output(new global::app.type.item.kind.json.Writer(utf8, global::app.View.Out, Ctx));

        // as the dict it stands for, never its characters quoted
        await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray())).IsEqualTo("""{"id":1}""");
    }

    // ── guards: 7, 8, 9 ──

    private async Task<json> Content() => (json)(await App.type.list["item"].Kinded("json").kind.Load(
        System.Text.Encoding.UTF8.GetBytes(Json), Ctx))!.Peek()!;

    [Test]
    public async Task AskedWhetherItIsEmptyThenRead_IsParsedOnce()
    {
        var content = await Content();

        // the truth is asked first, and its parse taken hold of; one collected before that is asked for again
        Item? parsed = null;
        for (var i = 0; i < 10 && parsed == null; i++)
        {
            await Assert.That(await content.AsBooleanAsync(Ctx)).IsTrue();
            Table<System.WeakReference<Item>>(typeof(json), "_opened", content).Single().Value.TryGetTarget(out parsed);
        }

        await Assert.That(parsed).IsNotNull();
        await Assert.That(ReferenceEquals(await new Data("orders", content, context: Ctx).Value(), parsed)).IsTrue();
    }

    [Test]
    public async Task OpenedInTwoContexts_IsParsedForEach()
    {
        var content = await Content();
        var user = await new Data("orders", content, context: Ctx).Value();
        var system = await new Data("orders", content, context: App.actor.list.System.Context).Value();

        await Assert.That(ReferenceEquals(user, system)).IsFalse();
    }

    [Test]
    public async Task AfterAFieldWasRead_ItStillKnowsWhatItCameFrom()
    {
        Orders();
        Listen();
        await Repeat(1, "file.read(Path=\"orders.json\"); variable.set(Name=%orders%, Value=%!data%)",
            "variable.set(Name=%id%, Value=%orders[0].id%)",
            "condition.if(Left=%orders%, Operator=\"is\", Right=\"json\") { output.write(Data=\"is json\") }",
            "output.write(Data=%orders!path%)");

        await Assert.That(Output).Contains("is json");
        await Assert.That(Output).Contains("orders.json");
    }
}
