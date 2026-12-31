using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Where a database lies and when it is made. These run on disk, not in a test's memory: an app kept on disk, in a
/// folder of its own.
/// </summary>
public class DatabaseFileTests
{
    private const string Products = "select product from orders order by id";
    private const string User = "users/%user.id%";

    // what lies in the folder of the users' databases, by name
    private static string Folders(Program program)
    {
        var users = program.At(".data/.db/users");
        return System.IO.Directory.Exists(users)
            ? string.Join(",", System.IO.Directory.GetDirectories(users).Select(System.IO.Path.GetFileName).Order(StringComparer.Ordinal)) : "";
    }

    // ---- a given path

    // a program with a user's database, whose Setup then says a data source at `path`
    private static async Task Refused(string path, Action<Program>? before = null, string? key = null)
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(In("users/5", Order("hat")))).IsSuccess();
        before?.Invoke(program);
        await program.Goal("/Setup.goal", Source(User, "UserTables"), Create(Log), Source("other", "UserTables", path));

        var stopped = await program.Start();

        // said in Setup already, and no step reaches it
        await stopped.IsFailure();
        if (key != null) await Assert.That(stopped.Error!.Key).IsEqualTo(key);
        await (await program.Run(In("other", Order("x")))).IsFailure();
        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat");
    }

    // a given path may never reach plang's own stores or a user's database
    [Test] public Task APathToTheSystemStore_IsRefused() => Refused(".data/system/data.sqlite");
    [Test] public Task APathIntoAUsersFolder_IsRefused() => Refused(".data/.db/users/5/data.sqlite");
    [Test] public Task APathThroughALink_IsRefused() => Refused("near/users/5/data.sqlite",
        program => System.IO.Directory.CreateSymbolicLink(program.At("near"), program.At(".data/.db")));
    [Test] public Task APathThroughDotDot_IsRefused() => Refused("sub/../.data/.db/users/5/data.sqlite");
    [Test] public Task APathIntoASubFoldersStore_IsRefused() => Refused("shop/.data/.db/data/data.sqlite");

    // made a link after Setup said it
    [Test] public async Task AGivenPathThatBecomesALink_IsRefusedAtTheNextStep()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Setup.goal", Source(User, "UserTables"), Source("shop", "UserTables", "shop.sqlite"));
        await (await program.Start()).IsSuccess();
        await (await program.Run(In("users/5", Order("hat")))).IsSuccess();
        System.IO.File.CreateSymbolicLink(program.At("shop.sqlite"), program.In("users/5"));

        await (await program.Run(In("shop", Order("x")))).IsFailure();

        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat");
    }

    [Test] public async Task AGivenPath_IsMadeLowerCase()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Setup.goal", Source("shop", "UserTables", "Shop.SQLite"));
        await (await program.Start()).IsSuccess();

        await (await program.Run(In("shop", Order("hat")))).IsSuccess();

        await Assert.That(Program.AskFile(program.At("shop.sqlite"), Products)).IsEqualTo("hat");
        await Assert.That(System.IO.Directory.GetFiles(program.Folder, "Shop*").Length).IsEqualTo(0);
    }

    // Old.sqlite is there and old.sqlite is not: the step stops, says to rename it, and nothing is made; so it is for a
    // folder on the way
    [Test]
    [Arguments("Old.sqlite", "old.sqlite")]
    [Arguments("Shop/old.sqlite", "shop")]
    [Arguments("shop/Old/old.sqlite", "old")]
    public async Task AFileWithACapital_Stops_SaysToRenameIt_AndNothingIsMade(string path, string name)
    {
        await using var program = await Program.WithUsers();
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(program.At(path))!);
        await System.IO.File.WriteAllTextAsync(program.At(path), "");
        await program.Goal("/Setup.goal", Source("old", "UserTables", path));

        var stopped = await program.Start();

        await Assert.That(stopped.Error!.Key).IsEqualTo("DatabaseCapital");
        await Assert.That(stopped.Error.Message).Contains($"Rename it to {name}.");
        await Assert.That(System.IO.Directory.GetFiles(program.Folder, "*.sqlite", new System.IO.EnumerationOptions { RecurseSubdirectories = true }).Length).IsEqualTo(1);
    }

    // put there after Setup ran: the step that would read past it, or make a second, stops
    [Test] public async Task AFileWithACapital_PutThereLater_StopsTheStep()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Setup.goal", Source("old", "UserTables", "old.sqlite"));
        await (await program.Start()).IsSuccess();
        await System.IO.File.WriteAllTextAsync(program.At("Old.sqlite"), "");

        foreach (var step in new[] { Order("x"), One("seen", Products) })
            await Assert.That((await program.Run(In("old", step))).Error!.Key).IsEqualTo("DatabaseCapital");
        await Assert.That(System.IO.File.Exists(program.At("old.sqlite"))).IsFalse();
    }

    // ---- a kind

    // a row in the system database's list whose kind is ../x.dll: the step stops, and nothing is loaded
    [Test] public async Task AKindThatIsAPath_StopsTheStep_AndLoadsNothing()
    {
        await using var program = await Program.WithUsers();
        var app = program.App;
        var system = app.actor.list.System.Context;
        await System.IO.File.WriteAllTextAsync(program.At("x.dll"), "no code");
        await (await app.store.Set("db.source", "shop", new global::app.data.@this("shop", new global::app.module.db.source.@this(
            new global::app.module.db.source.name.@this("shop", app.type.list), null, "../x.dll", "UserTables", app), context: system))).IsSuccess();
        await program.Made();

        var stopped = await program.Run(In("shop", Order("x")));

        await stopped.IsFailure();
        await Assert.That(stopped.Error!.Message).Contains("../x.dll");
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/shop"))).IsFalse();
    }

    // ---- a folder

    // two ids that differ only in capitals are two folders, also where the file system says they're one
    [Test] public async Task IdsThatDifferInCapitals_AreTwoFolders()
    {
        await using var program = await Program.WithUsers();

        // written out in a step it is a value too, and the same one
        await (await program.Run(Is("aB"), In(User, Order("one")), In("Users/aB", Order("two")), In("users/ab", Order("other")))).IsSuccess();

        await Assert.That(Folders(program)).IsEqualTo("ab,a~42");
        await Assert.That(program.Ask("users/a~42", Products)).IsEqualTo("one,two");
        await Assert.That(program.Ask("users/ab", Products)).IsEqualTo("other");
    }

    // 5 as a number and as a text is one folder, users/5
    [Test] public async Task ANumberAndTheSameAsText_AreOneFolder()
    {
        await using var program = await Program.WithUsers();

        foreach (var id in new object[] { 5, 5L, "5", 5.0, 5m })
            await (await program.Run(Is(id), In(User, Order("x")))).IsSuccess();
        await (await program.Run(Is(5.5), In(User, Order("x")))).IsFailure();

        await Assert.That(Folders(program)).IsEqualTo("5");
        await Assert.That(program.Ask("users/5", "select count(*) from orders")).IsEqualTo("5");
    }

    [Test] public async Task AGuid_IsAName()
    {
        await using var program = await Program.WithUsers();
        var id = System.Guid.NewGuid();

        await (await program.Run(Is(id), In(User, Order("x")), Is(id.ToString()), In(User, Order("y")))).IsSuccess();

        await Assert.That(program.Ask($"users/{id:D}", Products)).IsEqualTo("x,y");
    }

    // two variables: values that look alike when they are put together are four folders, and none is another's
    [Test] public async Task TwoValues_AreTwoFolders_HoweverTheyLookTogether()
    {
        await using var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders));
        await program.Goal("/Setup.goal", Source("%company.id%/%user.id%", "UserTables"));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();

        var pairs = new[] { ("1-2", "3"), ("1", "2-3"), ("1/2", "3"), ("1", "2/3"), ("1~2f2", "3") };
        foreach (var (company, user) in pairs)
            await (await program.Run(Set("company", new Dictionary<string, object?> { ["id"] = company }), Is(user),
                In("%company.id%/%user.id%", Order($"{company} {user}")))).IsSuccess();

        await Assert.That(program.Ask("1-2/3", Products)).IsEqualTo("1-2 3");
        await Assert.That(program.Ask("1/2-3", Products)).IsEqualTo("1 2-3");
        await Assert.That(program.Ask("1~2f2/3", Products)).IsEqualTo("1/2 3");
        await Assert.That(program.Ask("1/2~2f3", Products)).IsEqualTo("1 2/3");
        await Assert.That(program.Ask("1~7e2f2/3", Products)).IsEqualTo("1~2f2 3");
    }

    // each its own folder, inside .data/.db/users; an Icelandic letter composed and decomposed are two ids
    [Test]
    [Arguments("5/", "5~2f")]
    [Arguments("../7", "~2e~2e~2f7")]
    [Arguments("..", "~2e~2e")]
    [Arguments("a b", "a~20b")]
    [Arguments("%x%", "~25x~25")]
    [Arguments("\u00F3", "~c3~b3")]
    [Arguments("o\u0301", "o~cc~81")]
    public async Task AnyOtherCharacter_IsWrittenAsItsCode_InsideTheDataSourcesFolder(string id, string folder)
    {
        await using var program = await Program.WithUsers();
        // as it comes from outside: its characters, and no variable in it
        await program.User.Variable.Set("user", Make.Dict(new Dictionary<string, object?> { ["id"] = id }, program.User));

        await (await program.Run(In(User, Order("hat")))).IsSuccess();

        await Assert.That(Folders(program)).IsEqualTo(folder);
        await Assert.That(program.Ask($"users/{folder}", Products)).IsEqualTo("hat");
        await Assert.That(System.IO.Directory.GetDirectories(program.At(".data/.db")).Select(System.IO.Path.GetFileName).Order()).IsEquivalentTo(new[] { "data", "users" });
    }

    [Test]
    [Arguments("con", "~63on")]
    [Arguments("com1", "~63om1")]
    [Arguments("nul", "~6eul")]
    public async Task ADeviceName_IsWrittenInTheCodeForm(string id, string folder)
    {
        await using var program = await Program.WithUsers();

        await (await program.Run(Is(id), In(User, Order("hat")), Is("console"), In(User, Order("x")))).IsSuccess();

        await Assert.That(Folders(program)).IsEqualTo(string.Join(",", new[] { folder, "console" }.Order(StringComparer.Ordinal)));
    }

    // 64 characters, all in the code form
    [Test] public async Task AnIdOf64Characters_HasItsOwnFolder()
    {
        await using var program = await Program.WithUsers();

        await (await program.Run(Is(new string('A', 64)), In(User, Order("hat")))).IsSuccess();
        // two bytes each, and a folder's name has room for 85 in the code form
        var long_ = await program.Run(Is(new string('\u00F3', 64)), In(User, Order("hat")));

        await Assert.That(Folders(program)).IsEqualTo(string.Concat(Enumerable.Repeat("~41", 64)));
        await Assert.That(long_.Error!.Key).IsEqualTo("DataSourceValueRefused");
    }

    // stops, and no folder is made
    [Test]
    [Arguments(65)]
    [Arguments(10_000)]
    public async Task ALongerId_Stops(int length)
    {
        await using var program = await Program.WithUsers();

        await Assert.That((await program.Run(Is(new string('a', length)), In(User, Order("hat")))).Error!.Key).IsEqualTo("DataSourceValueRefused");

        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users"))).IsFalse();
    }

    [Test] public async Task ADataSourceName_IsLowerCase()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Setup.goal", Source("Shop", "UserTables"));
        await (await program.Start()).IsSuccess();

        await (await program.Run(In("SHOP", Order("a")), In("shop", Order("b")))).IsSuccess();

        await Assert.That(program.Ask("shop", Products)).IsEqualTo("a,b");
    }

    // a variable in a name is a text, a whole number or a guid: anything else stops, and no folder is made. A secret
    // would give every user the folder ****.
    [Test]
    [Arguments("empty")]
    [Arguments("never set")]
    [Arguments("secret")]
    [Arguments("yes/no")]
    [Arguments("date")]
    [Arguments("list")]
    [Arguments("dict")]
    public async Task AnIdThatIsNoName_Stops_AndMakesNoFolder(string what)
    {
        await using var program = await Program.WithUsers();
        object? id = what switch
        {
            "empty" => "", "yes/no" => true, "date" => new DateTimeOffset(2026, 12, 30, 0, 0, 0, TimeSpan.Zero),
            "list" => Make.List(new object?[] { 5 }, program.User), "dict" => Make.Dict(new Dictionary<string, object?> { ["id"] = 5 }, program.User),
            "secret" => new global::app.type.item.sensitive.@this("made-up-for-this-test", program.App.type.list["sensitive"]),
            _ => null,
        };
        if (what != "never set") await program.User.Variable.Set("user", Make.Dict(new Dictionary<string, object?> { ["id"] = id }, program.User));

        foreach (var step in new[] { In(User, Order("hat")), In(User, One("seen", Products)), On(User) })
        {
            var stopped = await program.Run(step);
            await Assert.That(stopped.Error!.Key).IsEqualTo(what == "never set" ? "VariableNotFound" : "DataSourceValueRefused");
            await Assert.That(stopped.Error.Message).DoesNotContain("made-up-for-this-test");
        }
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users"))).IsFalse();
    }

    // none has the name: it says which there are
    [Test]
    [Arguments("userz/5")]
    [Arguments("users")]
    [Arguments("users/5/6")]
    [Arguments("%any%/5")]
    public async Task ANameNoneHas_Stops_AndSaysWhichThereAre(string name)
    {
        await using var program = await Program.WithUsers();

        var stopped = await program.Run(Set("any", "users"), In(name, Order("hat")));

        await Assert.That(stopped.Error!.Key).IsEqualTo("DataSourceNotFound");
        await Assert.That(stopped.Error.Message).Contains("data, users/%user.id%");
    }

    // ---- a link

    // one user's folder is a link to another's, there before the first use
    [Test] public async Task AUsersFolderThatIsALink_IsRefused()
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(In("users/5", Order("hat")))).IsSuccess();
        System.IO.Directory.CreateSymbolicLink(program.At(".data/.db/users/6"), program.At(".data/.db/users/5"));

        foreach (var step in new[] { Order("x"), One("seen", Products) })
            await Assert.That((await program.Run(In("users/6", step))).Error!.Key).IsEqualTo("DatabaseLinked");
        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat");
    }

    // each of the files SQLite makes beside a user's own: read into it, another's rows would be this user's
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("-wal")]
    [Arguments("-shm")]
    [Arguments("-journal")]
    public async Task AFileBesideAUsersOwn_ThatIsALinkToAnothers_IsRefused(string suffix)
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(In("users/5", Order("hat")), In("users/6", Order("own")))).IsSuccess();
        // opened anew, as by a program that starts
        await (await program.Start()).IsSuccess();
        System.IO.File.Delete(program.In("users/5") + suffix);
        System.IO.File.CreateSymbolicLink(program.In("users/5") + suffix, program.In("users/6"));

        foreach (var step in new[] { Order("x"), One("seen", Products) })
            await Assert.That((await program.Run(In("users/5", step))).Error?.Key).IsEqualTo("DatabaseLinked");
        await Assert.That(program.Ask("users/6", Products)).IsEqualTo("own");
    }

    // swapped for a link while the database is in use
    [Test] public async Task AUsersFolderSwappedForALinkInUse_IsRefused()
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(In("users/5", Order("hat")), In("users/6", Order("own")))).IsSuccess();
        System.IO.Directory.Move(program.At(".data/.db/users/6"), program.At("away"));
        System.IO.Directory.CreateSymbolicLink(program.At(".data/.db/users/6"), program.At(".data/.db/users/5"));

        // the connection it had is open on the file it opened; the next open is a new one
        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            using var run = program.User.Child(program.User.Actor, CancellationToken.None);
            var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked", In("users/6", Select("all", Products))(program), Sleep(300)(program)));
            return await goal.Start(run);
        }));

        await Assert.That(answers.Any(answer => !answer.Success)).IsTrue();
        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat");
    }

    // ---- when it is made

    // many selects on ids nobody has: nothing new on disk. Then one insert: one database. Then a select: the row.
    [Test] public async Task Reading_MakesNoFile_TheFirstWriteDoes()
    {
        await using var program = await Program.WithUsers();
        for (var i = 0; i < 1000; i += 50)
            await (await program.Run([.. Enumerable.Range(i, 50).Select(id => In($"users/{id}", Select("all", Products)))])).IsSuccess();
        await (await program.Run(In("users/5", Sql("query", "all", "pragma table_info(orders)")))).IsSuccess();
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users"))).IsFalse();

        await (await program.Run(In("users/5", Order("hat")), In("users/5", One("seen", Products)))).IsSuccess();

        await Assert.That(await program.Has("seen")).IsEqualTo("hat");
        await Assert.That(Folders(program)).IsEqualTo("5");
    }

    // two selects at once for two users nobody has written for, with insert into settings, owner=%user.id% in the
    // setup goal: each finds its own id, never the other's
    [Test] public async Task TwoReadsAtOnce_OfDatabasesThatArentThere_EachFindsItsOwn()
    {
        await using var program = await Program.WithUsers(Create("create table settings(id integer primary key, owner text)"), Sleep(50),
            Insert("insert into settings(id, owner) values (@id, @owner)", ("owner", "%user.id%")));

        var seen = await Task.WhenAll(Enumerable.Range(1, 8).Select(id => Task.Run(async () =>
        {
            using var run = program.User.Child(program.User.Actor, CancellationToken.None);
            var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked",
                In($"users/{id}", One("owner", "select owner from settings"))(program)));
            await (await goal.Start(run)).IsSuccess();
            return (await (await run.Variable.Get("owner")).Value())!.Clr<object>();
        })));

        await Assert.That(string.Join(",", seen)).IsEqualTo("1,2,3,4,5,6,7,8");
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users"))).IsFalse();
    }

    // signed in as 1, set data source users/%customer.id% with 5, then a first write: in users/5, and the setup
    // goal's %user.id% was 5
    [Test] public Task TheSetupGoalsVariable_IsTheNamesValue_NeverTheSignedInUsers()
        => Owner(Is(1), Set("customer", new Dictionary<string, object?> { ["id"] = 5 }), On("users/%customer.id%"), Order("hat"));

    // the same with users/5 written out
    [Test] public Task ANameWrittenOut_GivesTheSetupGoalItsValue() => Owner(Is(1), On("users/5"), Order("hat"));

    private static async Task Owner(params Func<Program, Make.StepDef>[] step)
    {
        await using var program = await Program.WithUsers(Create(Orders), Create("create table settings(id integer primary key, owner text)"),
            Insert("insert into settings(id, owner) values (@id, @owner)", ("owner", "%user.id%")));

        await (await program.Run([.. step, Set("me", "%user.id%")])).IsSuccess();

        await Assert.That(program.Ask("users/5", "select owner from settings")).IsEqualTo("5");
        await Assert.That(Folders(program)).IsEqualTo("5");
        // the one who is signed in is who it was
        await Assert.That(await program.Has("me")).IsEqualTo(1);
    }

    // ---- how many are open

    // more users than there may be open databases: every row is there, and what nobody uses is closed
    [Test, Timeout(120_000)]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MoreUsersThanAreOpenAtOnce_AllRowsAreThere(bool isAtOnce, CancellationToken stop)
    {
        const int Users = 100;
        await using var program = await Program.WithUsers();
        await Max(program);
        for (var round = 0; round < 2; round++)
            if (isAtOnce)
                foreach (var answer in await Task.WhenAll(Enumerable.Range(0, Users).Select(id => Task.Run(() => For(id))))) await answer.IsSuccess();
            else
                for (var id = 0; id < Users; id++) await (await For(id)).IsSuccess();

        for (var id = 0; id < Users; id++) await Assert.That(program.Ask($"users/{id}", Products)).IsEqualTo($"{id},{id}");
        await Assert.That(Open(program)).IsLessThanOrEqualTo(10);

        async Task<global::app.data.@this> For(int id)
        {
            using var run = program.User.Child(program.User.Actor, CancellationToken.None);
            var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked",
                In($"users/{id}", Order($"{id}"))(program), In($"users/{id}", Select("all", Products))(program)));
            return await goal.Start(run);
        }
    }

    // one whose rows are still being read isn't closed under them
    [Test] public async Task OneThatIsRead_IsNotClosed()
    {
        await using var program = await Program.WithUsers();
        await Max(program);
        await (await program.Run([.. Enumerable.Range(0, 3).Select(i => In("users/first", Order($"{i}")))])).IsSuccess();

        // the rows wait with the goal, and each of the others is asked for in a run of its own beside it
        var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked", In("users/first", Select("all", Products))(program),
            Sleep(2500)(program), Set("many", "%all!count%")(program)));
        using var run = program.User.Child(program.User.Actor, CancellationToken.None);
        var reading = goal.Start(run);
        await Task.Delay(300);
        for (var id = 0; id < 80; id++) await (await program.Run(In($"users/{id}", Order("x")))).IsSuccess();
        await (await reading).IsSuccess();

        await Assert.That((await run.Variable.Get("many")).Peek().ToString()).IsEqualTo("3");
    }

    // one a step is on isn't closed between two of the step's connections: here its setup has ended and its row isn't in
    [Test] public async Task OneWhoseSetupIsRunning_IsNotClosed()
    {
        await using var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders));
        // while it is set up, more of the others are opened than may be open
        await program.Goal("/Others.goal", [.. Enumerable.Range(0, 80).Select(id => In($"users/{id}", Order("x")))]);
        await program.Goal("/ShopTables.goal", Create(Orders), Call("/Others"));
        await program.Goal("/Setup.goal", Source("users/%user.id%", "UserTables"), Source("shop", "ShopTables"));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();
        await Max(program);

        await (await program.Run(In("shop", Order("hat")))).IsSuccess();

        await Assert.That(program.Ask("shop", Products)).IsEqualTo("hat");
        await Assert.That(Open(program)).IsLessThanOrEqualTo(10);
    }

    // ten may be open
    private static async Task Max(Program program) => await (await program.Run(Set("!db.setting.open.max", 10))).IsSuccess();

    // how many databases in files the app has open
    private static int Open(Program program)
    {
        var sqlite = program.App.Code.Get<global::app.module.db.code.IDatabase>("sqlite").Item1!;
        return Opened.Databases(sqlite).Count;
    }
}
