using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;
using data = global::app.data.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// <c>delete data source users/%user.id%</c>: the person who runs the program is asked, and only their yes deletes it. What is
/// deleted is what was asked about, all of it and nothing else.
/// </summary>
public class DatabaseRemoveTests
{
    private const string All = "select group_concat(product) from (select product from orders order by id)";
    private const string Question = "Delete the database users/5 and everything in it? It can't be brought back. (y/n)";

    // the program's input: it keeps each question, and answers what `answer` says when that is done
    private sealed class Person : global::app.channel.@this
    {
        private readonly Func<Task<object?>> _answer;

        internal System.Collections.Concurrent.ConcurrentQueue<string> Asked { get; } = new();

        internal Person(Program program, Func<Task<string?>> answer, global::app.actor.@this? actor = null) : base((actor ?? program.User.Actor!).Channel)
        {
            _answer = async () => await answer();
            Name = "input";
            Direction = ChannelDirection.Bidirectional;
            (actor ?? program.User.Actor!).Channel.Register(this);
        }

        internal Person(Program program, string? answer = "y") : this(program, () => Task.FromResult(answer)) { }

        // one that answers with a value of plang's
        internal Person(Program program, global::app.type.item.@this answer) : this(program) => _answer = () => Task.FromResult<object?>(answer);

        public override Task<data> Write(data data, CancellationToken ct = default) => Task.FromResult(data.Context.Ok());
        public override Task<data> Read(CancellationToken ct = default) => Task.FromResult(Context!.Null());
        public override async Task<data> Ask(global::app.module.output.ask action, CancellationToken ct = default)
        {
            Asked.Enqueue((await action.Question!.Value())!.ToString()!);
            // as somebody who types does: a question that is asked again and again lets a test's time end
            await Task.Yield();
            return action.Context.Ok(await _answer());
        }
    }

    private static Func<Program, Make.StepDef> Remove(string name)
        => program => Make.Step($"delete data source {name}", Make.Action(program.Writer, "db", "remove", Make.Param(program.Writer, "Name", name, "db.name")));

    // a program with the row `hat` in users/5
    private static async Task<Program> Started()
    {
        var program = await Program.WithUsers();
        await (await program.Run(In("users/5", Order("hat")))).IsSuccess();
        return program;
    }

    private static async Task<data> Beside(Program program, params Func<Program, Make.StepDef>[] step)
    {
        using var run = program.User.Child(program.User.Actor, CancellationToken.None);
        return await Goal(program, run, step);
    }

    private static async Task<data> Goal(Program program, global::app.actor.context.@this run, params Func<Program, Make.StepDef>[] step)
    {
        var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked", step.Select(each => each(program)).ToArray()));
        return await goal.Start(run);
    }

    private static bool IsThere(Program program, string source) => System.IO.File.Exists(program.In(source));

    // ---- the question

    [Test] public async Task OnAYes_ItIsGone_WithItsFolder_AndTheNextWriteMakesANewOne()
    {
        await using var program = await Started();
        var person = new Person(program);

        await (await program.Run(Remove("users/5"))).IsSuccess();

        await Assert.That(string.Join("|", person.Asked)).IsEqualTo(Question);
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users/5"))).IsFalse();
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users"))).IsTrue();
        // a read makes none, and the data source is the app's still
        await (await program.Run(In("users/5", Select("none", "select product from orders")), Set("many", "%none!count%"))).IsSuccess();
        await Assert.That((await program.User.Variable.Get("many")).Peek().ToString()).IsEqualTo("0");
        await Assert.That(IsThere(program, "users/5")).IsFalse();
        await (await program.Run(In("users/5", Order("new")))).IsSuccess();
        await Assert.That(program.Ask("users/5", All)).IsEqualTo("new");
    }

    // an input whose answer comes later, as over the web: the goal stops there with the question
    private sealed class Later : global::app.channel.type.message.@this
    {
        internal Later(Program program) : base(program.User.Actor!.Channel)
        {
            Name = "input";
            Direction = ChannelDirection.Bidirectional;
            program.User.Actor.Channel.Register(this);
        }

        public override Task<data> Write(data data, CancellationToken ct = default) => Task.FromResult(data.Context.Ok());
        public override Task<data> Read(CancellationToken ct = default) => Task.FromResult(Context!.Null());
    }

    [Test] public async Task WhenTheAnswerComesLater_TheQuestionIsTheAnswer_AndNothingIsDeleted()
    {
        await using var program = await Started();
        _ = new Later(program);

        var answer = await program.Run(Remove("users/5"));

        await Assert.That(answer.ShouldExit()).IsTrue();
        await Assert.That(program.Ask("users/5", All)).IsEqualTo("hat");
    }

    // null is what a goal that answers for the program and returns nothing gives
    [Test, Timeout(30_000)]
    [Arguments("n")]
    [Arguments("")]
    [Arguments(null)]
    public async Task OnAnyOtherAnswer_NothingIsDeleted(string? answer, CancellationToken stop)
    {
        await using var program = await Started();
        _ = new Person(program, answer);

        var stopped = await program.Run(Remove("users/5"), In("users/5", Order("after")));

        await Assert.That(stopped.Error!.Key).IsEqualTo("PermissionDenied");
        await Assert.That(program.Ask("users/5", All)).IsEqualTo("hat");
    }

    // a secret says nothing of what it holds, a yes neither, and asking again would only give it again
    [Test, Timeout(30_000)] public async Task ASecretAsTheAnswer_IsNoYes_AndIsAskedForOnce(CancellationToken stop)
    {
        await using var program = await Started();
        var person = new Person(program, new global::app.type.item.sensitive.@this("y", program.App.type.list["sensitive"]));

        var stopped = await program.Run(Remove("users/5")).WaitAsync(TimeSpan.FromSeconds(15), stop);

        await Assert.That(stopped.Error!.Key).IsEqualTo("PermissionDenied");
        await Assert.That(stopped.Error.list.Single().Key).IsEqualTo("SecretInside");
        await Assert.That(string.Join("|", person.Asked)).IsEqualTo(Question);
        await Assert.That(program.Ask("users/5", All)).IsEqualTo("hat");
    }

    // what isn't an answer is said, and asked again
    [Test, Timeout(30_000)] public async Task AnAnswerThatIsNeither_IsAskedAgain(CancellationToken stop)
    {
        await using var program = await Started();
        var answer = new Queue<string>(["maybe", " y "]);
        var person = new Person(program, () => Task.FromResult<string?>(answer.Dequeue()));

        await (await program.Run(Remove("users/5"))).IsSuccess();

        await Assert.That(string.Join("|", person.Asked)).IsEqualTo($"{Question}|Invalid answer 'maybe'. {Question}");
        await Assert.That(IsThere(program, "users/5")).IsFalse();
    }

    // nobody is there to ask: the program's input is at its end. Nothing a step or an event has said is an answer
    [Test]
    [Arguments("")]
    [Arguments("variable")]
    [Arguments("event on the input")]
    [Arguments("event on output.ask")]
    public async Task WithNobodyToAsk_NothingIsDeleted_WhateverAStepOrAnEventSays(string says)
    {
        await using var program = await Started();
        program.User.Actor!.Channel.Register(new StreamChannel(program.User.Actor.Channel, global::app.channel.list.@this.Input,
            new System.IO.MemoryStream(), ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });
        await program.Goal("/Yes.goal", Set("!ask.answer", "y"), Do("goal", "return", ("Data", "y")));
        if (says == "variable") await (await program.Run(Set("!ask.answer", "y"))).IsSuccess();
        if (says.StartsWith("event"))
            foreach (var when in new[] { "before", "after" })
                await (await Make.Action(program.User, "on", "event", ("Event", says.EndsWith("input") ? "%!channel.input.on.ask%" : "%!app.module.output.ask.on.start%"),
                    ("When", when), ("Action", Make.Call(program.User, "/Yes"))).Start(program.User)).IsSuccess();

        var stopped = await program.Run(Remove("users/5"));

        await Assert.That(stopped.Error!.Key).IsEqualTo("PermissionDenied");
        await Assert.That(program.Ask("users/5", All)).IsEqualTo("hat");
    }

    // the developer has said who answers for the program: a goal of it
    [Test]
    [Arguments("y")]
    [Arguments("n")]
    public async Task AnInputChannelOfTheProgramsOwn_AnswersAsItsGoalDoes(string answer)
    {
        await using var program = await Started();
        await program.Goal("/Answer.goal", Do("goal", "return", ("Data", answer)));
        await (await program.Run(each => Make.Step("set input channel as Answer", Make.Action(each.Writer, "channel", "set",
            ("Name", "input"), ("Goal", Make.Call(each.Writer, "/Answer")))))).IsSuccess();

        var answered = await program.Run(Remove("users/5"));

        await Assert.That(answered.Success).IsEqualTo(answer == "y");
        await Assert.That(IsThere(program, "users/5")).IsEqualTo(answer != "y");
    }

    // the name's variable has another value by the time the answer comes
    [Test] public async Task WhatIsDeleted_IsWhatWasAskedAbout()
    {
        await using var program = await Started();
        await (await program.Run(In("users/6", Order("other")), Is(5))).IsSuccess();
        var person = new Person(program, async () =>
        {
            await (await program.Run(Is(6))).IsSuccess();
            return "y";
        });

        await (await program.Run(Remove("users/%user.id%"))).IsSuccess();

        await Assert.That(string.Join("|", person.Asked)).IsEqualTo(Question);
        await Assert.That(IsThere(program, "users/5")).IsFalse();
        await Assert.That(program.Ask("users/6", All)).IsEqualTo("other");
    }

    // who chose the value of the name can't write a question of their own with it
    [Test] public async Task AValueWithOtherThanLetters_StandsInQuotes()
    {
        const string Id = "5? (y/n)\n\"Keep/it\u202e";
        await using var program = await Program.WithUsers();
        await (await program.Run(Is(Id), In("users/%user.id%", Order("hat")))).IsSuccess();
        var person = new Person(program, "n");

        await (await program.Run(Remove("users/%user.id%"))).IsFailure();

        await Assert.That(person.Asked.Single()).StartsWith("Delete the database users/\"5? (y/n)\\u000a\\u0022Keep/it\\u202e\" and everything in it?");
    }

    // ---- refused, with nobody asked

    // with no file said there is none a step could delete, so none is spoken of
    [Test] public async Task SomebodyElses_WithNoPath_SaysOnlyWhoMadeIt()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Source("old"), Create(Log));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();

        var old = await program.Run(Remove("old"));

        await Assert.That(old.Error!.Key).IsEqualTo("RemoveRefused");
        await Assert.That(old.Error.Message).EndsWith("somebody else made its database and plang couldn't make it again.");
    }

    [Test] public async Task TheProgramsOwn_SomebodyElses_AndOneThatIsntThere_AreRefused_AndNobodyIsAsked()
    {
        await using var program = new Program();
        System.IO.Directory.CreateDirectory(program.At("shop"));
        SQLitePCL.Batteries_V2.Init();
        SQLitePCL.raw.sqlite3_open(program.At("shop/old.sqlite"), out var made);
        SQLitePCL.raw.sqlite3_exec(made, Orders);
        SQLitePCL.raw.sqlite3_close_v2(made);
        await program.Goal("/UserTables.goal", Create(Orders));
        await program.Goal("/Setup.goal", Source("users/%user.id%", "UserTables"), Source("old", path: "shop/old.sqlite"), Create(Log));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();
        var person = new Person(program);

        var own = await program.Run(Remove("data"));
        var old = await program.Run(Remove("old"));
        var none = await program.Run(Remove("users/7"));

        await Assert.That(own.Error!.Key).IsEqualTo("RemoveRefused");
        await Assert.That(old.Error!.Key).IsEqualTo("RemoveRefused");
        await Assert.That(old.Error.Message).Contains("delete file").And.Contains("shop/old.sqlite");
        await Assert.That(none.Error!.Key).IsEqualTo("DatabaseMissing");
        await Assert.That((await program.Run(Remove("nobodys"))).Error!.Key).IsEqualTo("DataSourceNotFound");
        await Assert.That(person.Asked.Count).IsEqualTo(0);
        await Assert.That(System.IO.File.Exists(program.Database) && System.IO.File.Exists(program.At("shop/old.sqlite"))).IsTrue();
    }

    // its file went past plang while it was open: it isn't there, whatever is known of the file it had
    [Test] public async Task OneWhoseFileIsGone_IsMissing_AndNobodyIsAsked()
    {
        await using var program = await Started();
        System.IO.Directory.Delete(program.At(".data/.db/users/5"), true);
        var person = new Person(program);

        await Assert.That((await program.Run(Remove("users/5"))).Error!.Key).IsEqualTo("DatabaseMissing");
        await Assert.That(person.Asked.Count).IsEqualTo(0);
    }

    // in Setup, in a setup goal, and in a goal that one of them calls, in parallel too
    [Test]
    [Arguments("Setup", false)]
    [Arguments("Setup", true)]
    [Arguments("UserTables", false)]
    [Arguments("UserTables", true)]
    public async Task InASetup_ItIsRefused_AndNobodyIsAsked(string where, bool isCalled)
    {
        await using var program = await Started();
        var step = isCalled ? Call("/Away") : Remove("users/5");
        await program.Goal("/Away.goal", Remove("users/5"));
        await program.Goal("/UserTables.goal", [Create(Orders), Create(Log), .. where == "UserTables" ? new[] { step } : []]);
        await program.Goal("/Setup.goal", [Source("users/%user.id%", "UserTables"), Create(Log), .. where == "Setup" ? new[] { step } : []]);
        var app = await program.Made();
        var person = new Person(program);

        var answer = await app.Start();
        if (where == "UserTables")
        {
            await answer.IsSuccess();
            answer = await program.Run(In("users/6", Order("x")));
        }

        await Assert.That(answer.Error!.Key).IsEqualTo("RemoveInSetup");
        await Assert.That(person.Asked.Count).IsEqualTo(0);
        await Assert.That(program.Ask("users/5", All)).IsEqualTo("hat");
    }

    [Test] public async Task ABuild_AsksNobody_AndDeletesNothing()
    {
        await using var built = new Built
        {
            With = app => app.actor.list.User.Channel.Register(new StreamChannel(app.actor.list.User.Channel, global::app.channel.list.@this.Input,
                new System.IO.MemoryStream("y\ny\n"u8.ToArray()), ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" }),
        };
        var file = built.At(".data/.db/users/5/data.sqlite");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        await System.IO.File.WriteAllTextAsync(file, "a user's");

        await built.Goal("/UserTables.goal", Built.Create("orders", Orders))
            .Goal("/Setup.goal", "create data source users/%user.id%, setup UserTables => db.source(Name=\"users/%user.id%\", Setup=\"UserTables\")")
            .Goal("/Start.goal", "delete data source users/5 => db.remove(Name=\"users/5\")").Build();

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(await System.IO.File.ReadAllTextAsync(file)).IsEqualTo("a user's");
        var input = (StreamChannel)built.User.Actor!.Channel.Get(global::app.channel.list.@this.Input)!;
        await Assert.That(input.Stream.Position).IsEqualTo(0);
    }

    // ---- what is deleted

    [Test] public async Task WhatLiesInsideItsFolder_Stays()
    {
        await using var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders));
        await program.Goal("/Setup.goal", Source("users/%user.id%", "UserTables"), Source("users/%user.id%/mail", "UserTables"));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();
        await (await program.Run(In("users/5", Order("hat")), In("users/5/mail", Order("letter")))).IsSuccess();
        _ = new Person(program);

        await (await program.Run(Remove("users/5"))).IsSuccess();

        await Assert.That(IsThere(program, "users/5")).IsFalse();
        await Assert.That(program.Ask("users/5/mail", All)).IsEqualTo("letter");
        await (await program.Run(In("users/5/mail", Order("next")), Remove("users/5/mail"))).IsSuccess();
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users/5/mail"))).IsFalse();
    }

    // its files alone: the folder is the program's
    [Test] public async Task OneWithAPath_LosesItsFiles_AndTheFolderStays()
    {
        await using var program = new Program();
        await program.Goal("/ShopTables.goal", Create(Orders));
        await program.Goal("/Setup.goal", Source("shop", "ShopTables", "shop/shop.sqlite"));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();
        await (await program.Run(In("shop", Order("hat")))).IsSuccess();
        var person = new Person(program);

        await (await program.Run(Remove("shop"))).IsSuccess();

        await Assert.That(person.Asked.Single()).Contains("the database shop and");
        await Assert.That(System.IO.Directory.Exists(program.At("shop"))).IsTrue();
        await Assert.That(System.IO.Directory.GetFileSystemEntries(program.At("shop")).Length).IsEqualTo(0);
        await (await program.Run(In("shop", Order("new")))).IsSuccess();
        await Assert.That(Program.AskFile(program.At("shop/shop.sqlite"), All)).IsEqualTo("new");
    }

    // a run that ended hard left SQLite's files beside it: they go too, also when nothing here has opened it
    [Test] public async Task WhatSQLiteLeftBesideIt_GoesToo()
    {
        await using var program = await Started();
        await (await program.Start()).IsSuccess();
        foreach (var suffix in new[] { "-wal", "-shm", "-journal" }) await System.IO.File.WriteAllTextAsync(program.In("users/5") + suffix, "left");
        _ = new Person(program);

        await (await program.Run(Remove("users/5"))).IsSuccess();

        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users/5"))).IsFalse();
    }

    // a folder is in the place of a file of SQLite's, with something in it, so it can't go: then the database's own file is there
    // still, and all that was in it
    [Test] public async Task WhenAFileCantBeDeleted_ItIsSaid_AndTheDatabaseIsThere()
    {
        await using var program = await Started();
        var stuck = program.In("users/5") + "-journal";
        _ = new Person(program, () =>
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(stuck, "in"));
            return Task.FromResult<string?>("y");
        });

        var stopped = await program.Run(Remove("users/5"));

        await Assert.That(stopped.Error!.Key).IsEqualTo("DatabaseNotDeleted");
        await Assert.That(stopped.Error.Message).Contains("data.sqlite-journal");
        await Assert.That(stopped.Error.list.Single().Key).IsEqualTo("DirectoryNotEmpty");
        System.IO.Directory.Delete(stuck, true);
        await (await program.Run(In("users/5", Order("after")))).IsSuccess();
        await Assert.That(program.Ask("users/5", All)).IsEqualTo("hat,after");
    }

    // somebody puts a link to another user's in its place while the question waits
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ALinkInItsPlace_DeletesNothingWhereItLeads(bool isFolder)
    {
        await using var program = await Started();
        await (await program.Run(In("users/6", Order("other")))).IsSuccess();
        _ = new Person(program, () =>
        {
            System.IO.Directory.Move(program.At(".data/.db/users/5"), program.At("away"));
            if (isFolder) System.IO.Directory.CreateSymbolicLink(program.At(".data/.db/users/5"), program.At(".data/.db/users/6"));
            else
            {
                System.IO.Directory.CreateDirectory(program.At(".data/.db/users/5"));
                System.IO.File.CreateSymbolicLink(program.In("users/5"), program.In("users/6"));
            }
            return Task.FromResult<string?>("y");
        });

        await Assert.That((await program.Run(Remove("users/5"))).Error!.Key).IsEqualTo("DatabaseLinked");

        await Assert.That(program.Ask("users/6", All)).IsEqualTo("other");
    }

    // the same file is gone while the question waits, as when another program deletes it: there is nothing left to say yes to
    [Test] public async Task ItGoesWhileTheQuestionWaits_ItIsMissing()
    {
        await using var program = await Started();
        _ = new Person(program, () =>
        {
            System.IO.Directory.Delete(program.At(".data/.db/users/5"), true);
            return Task.FromResult<string?>("y");
        });

        await Assert.That((await program.Run(Remove("users/5"))).Error!.Key).IsEqualTo("DatabaseMissing");
    }

    // a file beside the one a path says leads out of the app, so the gate asks a person: that is before anybody is kept from the
    // database, and a no leaves it as it is
    [Test, RunOn(TUnit.Core.Enums.OS.Linux), Timeout(30_000)] public async Task WhatTheGateRefuses_StaysAsItIs_AndNobodyWaitsForItsQuestion(CancellationToken stop)
    {
        await using var program = new Program();
        await program.Goal("/ShopTables.goal", Create(Orders));
        await program.Goal("/Setup.goal", Source("shop", "ShopTables", "shop/shop.sqlite"));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();
        await (await program.Run(In("shop", Order("hat")))).IsSuccess();
        var outside = program.Folder + "-outside.txt";
        await System.IO.File.WriteAllTextAsync(outside, "another's", stop);
        _ = new Person(program, () =>
        {
            System.IO.File.CreateSymbolicLink(program.At("shop/shop.sqlite-journal"), outside);
            return Task.FromResult<string?>("y");
        });
        var isWritten = false;
        var gate = new Person(program, async () =>
        {
            var writing = Beside(program, In("shop", Order("meanwhile")));
            isWritten = await Task.WhenAny(writing, Task.Delay(3000, stop)) == writing && (await writing).Success;
            return "n";
        }, program.App.actor.list.System);
        try
        {
            await Assert.That((await program.Run(Remove("shop"))).Error!.Key).IsEqualTo("PermissionDenied");

            await Assert.That(gate.Asked.Count).IsGreaterThan(0);
            await Assert.That(isWritten).IsTrue();
            await Assert.That(await System.IO.File.ReadAllTextAsync(outside, stop)).IsEqualTo("another's");
            System.IO.File.Delete(program.At("shop/shop.sqlite-journal"));
            await Assert.That(Program.AskFile(program.At("shop/shop.sqlite"), All)).StartsWith("hat,meanwhile");
        }
        finally { System.IO.File.Delete(outside); }
    }

    // ---- others on it

    // the rows of a select are read when somebody asks for them: they are read to their end first, whoever's they are
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task RowsThatAreStillRead_AreAllThere(bool isItsOwn)
    {
        await using var program = await Started();
        await (await program.Run([.. Enumerable.Range(0, 5).Select(i => In("users/5", Order($"{i}")))])).IsSuccess();
        _ = new Person(program);
        using var run = program.User.Child(program.User.Actor, CancellationToken.None);
        var select = In("users/5", Select("all", "select product from orders"));

        if (isItsOwn) await (await Goal(program, run, select, Remove("users/5"), Set("many", "%all!count%"))).IsSuccess();
        else
        {
            var reading = Goal(program, run, select, Sleep(600), Set("many", "%all!count%"));
            await Task.Delay(200);
            await (await Beside(program, Remove("users/5"))).IsSuccess();
            await (await reading).IsSuccess();
        }

        await Assert.That((await run.Variable.Get("many")).Peek().ToString()).IsEqualTo("6");
        await Assert.That(IsThere(program, "users/5")).IsFalse();
    }

    // a step has come to it and has no connection yet, or has one with nothing to be read: its files stay until it is done
    [Test, Timeout(30_000)]
    [Arguments(true)]
    [Arguments(false)]
    public async Task WhoeverIsOnIt_ItsFilesStayUntilTheyAreDone(bool isStep, CancellationToken stop)
    {
        await using var program = await Started();
        _ = new Person(program);
        var sqlite = program.App.Code.Get<global::app.module.db.code.IDatabase>("sqlite").Item1!;
        var database = Opened.Databases(sqlite)[program.In("users/5")];
        var connection = isStep ? null : await database.connection.Take(program.User);
        if (isStep) await Assert.That(database.Enter()).IsTrue();

        var removing = Task.Run(() => Beside(program, Remove("users/5")), stop);
        await Task.Delay(400, stop);

        await Assert.That(removing.IsCompleted).IsFalse();
        await Assert.That(IsThere(program, "users/5")).IsTrue();
        if (isStep) database.Leave(); else connection!.Dispose();
        await (await removing).IsSuccess();
        await Assert.That(IsThere(program, "users/5")).IsFalse();
    }

    // users/7 is being set up, which takes `sleep`: its database is there, and a step is on it
    private static async Task<(Program Program, Task<data> Writing)> SetUp(int sleep)
    {
        var program = await Program.WithUsers(Create(Orders), Sleep(sleep), Create(Log));
        var writing = Task.Run(() => Beside(program, In("users/7", Order("hat"))));
        while (!IsThere(program, "users/7")) await Task.Delay(10);
        await Task.Delay(100);
        return (program, writing);
    }

    [Test, Timeout(30_000)] public async Task AStepThatIsOnIt_IsWaitedFor(CancellationToken stop)
    {
        var (program, writing) = await SetUp(1000);
        await using var made = program;
        var person = new Person(program);

        await (await program.Run(Remove("users/7"))).IsSuccess();

        await Assert.That(writing.IsCompleted).IsTrue();
        await (await writing).IsSuccess();
        await Assert.That(person.Asked.Count).IsEqualTo(1);
        await Assert.That(IsThere(program, "users/7")).IsFalse();
    }

    [Test, Timeout(60_000)] public async Task AStepThatTakesTooLong_StopsIt_AndNothingIsDeleted(CancellationToken stop)
    {
        var (program, writing) = await SetUp(7000);
        await using var made = program;
        _ = new Person(program);

        await Assert.That((await program.Run(Remove("users/7"))).Error!.Key).IsEqualTo("DatabaseBusy");

        await (await writing).IsSuccess();
        await (await program.Run(In("users/7", Order("next")))).IsSuccess();
        await Assert.That(program.Ask("users/7", All)).IsEqualTo("hat,next");
    }

    // the run stops while it waits: nothing is deleted, and others come to it as before
    [Test, Timeout(60_000)] public async Task ARunThatStopsMeanwhile_DeletesNothing(CancellationToken stop)
    {
        var (program, writing) = await SetUp(1500);
        await using var made = program;
        _ = new Person(program);
        using var cancel = new CancellationTokenSource(300);
        using var run = program.User.Child(program.User.Actor, cancel.Token);

        await (await Goal(program, run, Remove("users/7"))).IsFailure();

        await (await writing).IsSuccess();
        await (await program.Run(In("users/7", Order("next")))).IsSuccess();
        await Assert.That(program.Ask("users/7", All)).IsEqualTo("hat,next");
    }

    // both are asked, and both say yes: one deletes it, and the other finds none
    [Test, Timeout(30_000)] public async Task TwoWhoDeleteTheSame_OneDoes(CancellationToken stop)
    {
        await using var program = await Started();
        using var both = new CountdownEvent(2);
        _ = new Person(program, async () =>
        {
            both.Signal();
            await Task.Run(() => both.Wait(stop), stop);
            return "y";
        });

        var answers = await Task.WhenAll(Task.Run(() => Beside(program, Remove("users/5"))), Task.Run(() => Beside(program, Remove("users/5"))));

        await Assert.That(answers.Count(answer => answer.Success)).IsEqualTo(1);
        await Assert.That(answers.Single(answer => !answer.Success).Error!.Key).IsEqualTo("DatabaseMissing");
        await Assert.That(IsThere(program, "users/5")).IsFalse();
    }

    // nobody waits for the person: what is written meanwhile is in what they said yes to
    [Test, Timeout(30_000)] public async Task AWriteWhileTheQuestionWaits_DoesntWait_AndGoesWithTheRest(CancellationToken stop)
    {
        await using var program = await Started();
        _ = new Person(program, async () =>
        {
            await (await Beside(program, In("users/5", Order("late"))).WaitAsync(TimeSpan.FromSeconds(3), stop)).IsSuccess();
            await Assert.That(program.Ask("users/5", All)).IsEqualTo("hat,late");
            return "y";
        });

        await (await program.Run(Remove("users/5"), In("users/5", Order("new")))).IsSuccess();

        await Assert.That(program.Ask("users/5", All)).IsEqualTo("new");
    }

    // a write that comes while it is deleted waits for that, and its row is in the new one
    [Test, Timeout(60_000)] public async Task AWriteThatComesWhileItIsDeleted_IsInTheNewOne(CancellationToken stop)
    {
        var (program, writing) = await SetUp(1500);
        await using var made = program;
        _ = new Person(program);
        var removing = Task.Run(() => Beside(program, Remove("users/7")), stop);
        await Task.Delay(400, stop);

        var late = Task.Run(() => Beside(program, In("users/7", Order("late"))), stop);

        await (await writing).IsSuccess();
        await (await removing).IsSuccess();
        await (await late).IsSuccess();
        await Assert.That(program.Ask("users/7", All)).IsEqualTo("late");
    }

    // others write all the time while it is deleted again and again: none of them fails, and what is written after the last
    // is there
    [Test, Timeout(60_000)] public async Task DeletedWhileManyWrite_NoneFails_AndNoneThatCameAfterIsLost(CancellationToken stop)
    {
        await using var program = await Started();
        _ = new Person(program);
        var isLast = false;
        var after = new System.Collections.Concurrent.ConcurrentBag<string>();
        var writing = Enumerable.Range(0, 4).Select(writer => Task.Run(async () =>
        {
            for (int i = 0, late = 0; late < 10; i++)
            {
                var isAfter = Volatile.Read(ref isLast);
                await (await Beside(program, In("users/5", Order($"{writer}-{i}")))).IsSuccess();
                if (!isAfter) continue;
                after.Add($"{writer}-{i}");
                late++;
            }
        }, stop)).ToList();
        for (var i = 0; i < 10; i++)
        {
            // it isn't there right after the last time, until somebody writes
            var answer = await Beside(program, Remove("users/5"));
            if (!answer.Success) await Assert.That(answer.Error!.Key).IsEqualTo("DatabaseMissing");
            await Task.Delay(20, stop);
        }
        Volatile.Write(ref isLast, true);
        await Task.WhenAll(writing);

        await Assert.That(after.Except(program.Ask("users/5", "select product from orders").Split(',')).Count()).IsEqualTo(0);
    }

    // another program has the file open: its next write finds it gone and makes a new one
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)] public async Task AnotherProgramThatHasItOpen_WritesInANewOne()
    {
        await using var program = await Started();
        await using var other = global::PLang.Tests.Root.App(program.Folder).TestSigning();
        await (await other.Start()).IsSuccess();
        var its = other.actor.list.User.Context;
        var goal = async (string row) => await (await RealGoalLoad.ViaChannel(other, Make.Goal(program.Writer, "Asked", In("users/5", Order(row))(program)))).Start(its);
        await (await goal("other")).IsSuccess();
        _ = new Person(program);

        await (await program.Run(Remove("users/5"))).IsSuccess();
        await Assert.That(IsThere(program, "users/5")).IsFalse();
        await (await goal("after")).IsSuccess();

        await Assert.That(program.Ask("users/5", All)).IsEqualTo("after");
    }

    // ---- a test's

    // it is in memory there, and goes as a file does
    [Test] public async Task InATest_ItIsGoneToo()
    {
        await using var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders));
        await program.Goal("/Setup.goal", Source("users/%user.id%", "UserTables"));
        await program.Goal("/Answer.goal", Do("goal", "return", ("Data", "y")));
        await program.Goal("/Start.goal", In("users/5", Order("hat")),
            each => Make.Step("set input channel as Answer", Make.Action(each.Writer, "channel", "set", ("Name", "input"), ("Goal", Make.Call(each.Writer, "/Answer")))),
            Remove("users/5"), In("users/5", Order("new")), In("users/5", Select("rows", "select product from orders")),
            Do("file", "save", ("Path", "rows.txt"), ("Value", "%rows!count%")));
        await using var test = await global::PLang.Tests.Parent.App(program.Folder).OneTest();
        await using var app = global::PLang.Tests.Root.Sub(test.actor.list.User, program.Folder);

        await (await app.Start()).IsSuccess();

        await Assert.That(await System.IO.File.ReadAllTextAsync(program.At("rows.txt"))).IsEqualTo("1");
    }
}
