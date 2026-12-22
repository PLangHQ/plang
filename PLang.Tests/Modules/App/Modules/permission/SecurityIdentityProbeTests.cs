using Verb = global::app.type.item.path.verb;
using Path = global::app.type.item.path.@this;
using Default = global::app.module.permission.code.Default;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.permission;

/// <summary>Security review probes, identity round. They print what happens; they pin nothing.</summary>
public class SecurityIdentityProbeTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_secprobe_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app", "sub"));
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    private static readonly object Gate = new();
    private static void Say(string line)
    {
        lock (Gate) System.IO.File.AppendAllText("/tmp/claude-0/s/595815167887/scratchpad/probe.out", line + "\n");
    }

    private static Path Place(global::app.@this app, string absolute)
        => new global::app.type.item.path.file.@this(absolute, app.type.list["path"].Kinded("file")).Relative(app.actor.list.System.Context);

    private static async Task<Identity> IdentityOf(global::app.@this app)
        => (Identity)(await (await app.actor.list.System.Identity(app.actor.list.System.Context)).Value())!;

    private static async Task<global::app.data.@this> Given(global::app.@this giver, Identity to, Path path, bool run, TimeSpan? expires)
    {
        var context = giver.actor.list.System.Context;
        var give = new global::app.module.permission.give(context)
        {
            Identity = context.Ok(to),
            Path = context.Ok(path),
            Verbs = null,
            Run = context.Ok<global::app.type.item.@bool.@this>(run),
            Expires = expires is { } e ? context.Ok<global::app.type.item.duration.@this>((global::app.type.item.duration.@this)e) : null,
        };
        return await new global::app.goal.step.action.composed.@this(give, context).Start(context);
    }

    private static async Task<global::app.data.@this> Checked(global::app.@this app, Path path, global::app.actor.context.@this context)
    {
        var check = new global::app.module.permission.check(context)
        {
            Path = context.Ok(path),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(Verb.read, app.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        };
        return await new global::app.goal.step.action.composed.@this(check, context).Start(context);
    }

    private static string Answer(global::app.data.@this d) => d.Success ? "ALLOWED" : d.Error!.Key + ": " + d.Error.Message;

    // Can an app revive a permission that has expired, by setting %NowUtc% in its own memory?
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExpiredPermission_AfterTheAppSetsNowUtc(bool run)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        var holder = sub.App(place);
        var past = DateTimeOffset.UtcNow.AddMinutes(-10);

        foreach (var actor in new[] { "user", "system" })
        {
            var who = actor == "user" ? sub.actor.list.User : sub.actor.list.System;
            var given = await Given(holder, await IdentityOf(sub), place, run, TimeSpan.FromSeconds(1));
            await given.IsSuccess();
            using var context = new global::app.actor.context.@this(sub, who);
            var kept = await sub.Code.Get<global::app.module.permission.code.IPermission>().Item1!.Keep(given.As<Path>(), context);
            Say($"run={run} actor={actor} kept: {Answer(kept)}");
            Say($"run={run} actor={actor} before expiry: {Answer(await Checked(sub, place, context))}");
            while (DateTimeOffset.UtcNow <= given.Signature!.Expires!.Value) await Task.Delay(200);
            Say($"run={run} actor={actor} after expiry: {Answer(await Checked(sub, place, context))}");
            await context.Variable.Set("NowUtc", past);
            Say($"run={run} actor={actor} after `set %NowUtc%` in the asker's run: {Answer(await Checked(sub, place, context))}");
            await who.Context.Variable.Set("NowUtc", past);
            Say($"run={run} actor={actor} after `set %NowUtc%` in the actor's memory: {Answer(await Checked(sub, place, context))}");
            await sub.actor.list.System.Context.Variable.Set("NowUtc", past);
            Say($"run={run} actor={actor} after `set %NowUtc%` in the system actor's memory: {Answer(await Checked(sub, place, context))}");
        }
    }

    // The identity handed to the holder's goal: is the asker's private key reachable from it?
    [Test]
    public async Task TheIdentityHandedToTheHolder_AndItsSecret()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var mine = await sub.actor.list.System.Identity(sub.actor.list.System.Context);
        var handed = mine.Copy("identity");
        var secret = await handed.Get("secret");
        var value = await secret.Value();
        Say($"%identity.secret% on the Data handed to the holder: {(value is null || secret.Peek().IsNull ? "null" : "a value of " + value.ToString()!.Length + " characters")}");
    }

    // The value a step would write (a text), and what the identity handed to the holder writes into a store
    [Test]
    public async Task ATextClock_AndTheHandedIdentityKept()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        var given = await Given(sub.App(place), await IdentityOf(sub), place, false, TimeSpan.FromSeconds(1));
        var system = sub.actor.list.System.Context;
        await (await sub.Code.Get<global::app.module.permission.code.IPermission>().Item1!.Keep(given.As<Path>(), system)).IsSuccess();
        while (DateTimeOffset.UtcNow <= given.Signature!.Expires!.Value) await Task.Delay(200);
        Say($"text clock, before: {Answer(await Checked(sub, place, system))}");
        await system.Variable.Set("NowUtc", "2000-01-01T00:00:00Z");
        Say($"text clock, stored row after `set %NowUtc% = \"2000-01-01T00:00:00Z\"` as system: {Answer(await Checked(sub, place, system))}");
        using var user = new global::app.actor.context.@this(sub, sub.actor.list.User);
        Say($"text clock, the same run asked as user: {Answer(await Checked(sub, place, user))}");

        // as `set %NowUtc% = "2000-01-01T00:00:00Z" as datetime`: the set action itself, with a type
        foreach (var who in new[] { sub.actor.list.System, sub.actor.list.User })
        {
            var context = who.Context;
            var set = await new global::app.goal.step.action.composed.@this(new global::app.module.variable.Set(context)
            {
                Name = new global::app.data.@this<global::app.type.item.variable.@this>("", new global::app.type.item.variable.@this("NowUtc", context.App.type.list), context: context),
                Value = context.Ok("2000-01-01T00:00:00Z"),
                Type = new global::app.data.@this<global::app.type.@this>("", context.App.type.list["datetime"], context: context),
            }, context).Start(context);
            Say($"variable.set as datetime: {Answer(set)}; NowUtc now reads {(await (await context.Variable.Get("NowUtc")).Value())}");
            Say($"stored row, expired, asked in that memory: {Answer(await Checked(sub, place, context))}");
        }

        var mine = await sub.actor.list.System.Identity(sub.actor.list.System.Context);
        await (await root.store.Set("probe", "handed", mine.Copy("identity"))).IsSuccess();
        var row = await root.store.Get<Identity>("probe", "handed");
        var kept = (Identity?)await row.Value();
        Say($"handed identity kept in the holder's store: private key {(kept?.Secret is null ? "not there" : "there, " + kept.Secret.ToString().Length + " characters")}");
    }

    // An archive's hard link (unpacked as a copy) or symbolic link naming a store: does a key come out where the app reads it?
    [Test]
    public async Task AnArchiveNamingAStore()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        await using var root = global::PLang.Tests.Root.App(folder);
        await IdentityOf(root);
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(folder, "sub"));
        await IdentityOf(sub);
        var context = root.actor.list.User.Context;
        var databases = System.IO.Directory.GetFiles(folder, "data.sqlite", System.IO.SearchOption.AllDirectories)
            .Select(f => System.IO.Path.GetRelativePath(folder, f).Replace('\\', '/')).ToList();
        Say("archive: databases " + string.Join(", ", databases));

        var n = 0;
        async Task Unpacked(string what, params System.Formats.Tar.TarEntry[] entries)
        {
            var tar = new MemoryStream();
            using (var writer = new System.Formats.Tar.TarWriter(tar, System.Formats.Tar.TarEntryFormat.Pax, leaveOpen: true))
                foreach (var entry in entries) writer.WriteEntry(entry);
            tar.Position = 0;
            var bundle = (global::app.module.archive.type.archive.kind.tar.@this)context.App.type.list[typeof(global::app.module.archive.type.archive.@this)].kind["tar"]!;
            var done = await bundle.Unpack(tar, null, context.File(folder), global::app.type.item.size.@this.Create(10_000_000, context), context);
            var got = System.IO.Path.Combine(folder, "got" + n);
            Say($"archive, {what}: {Answer(done)}; got{n} {(System.IO.File.Exists(got) ? "HOLDS " + new System.IO.FileInfo(got).Length + " bytes" : "absent")}");
        }
        System.Formats.Tar.PaxTarEntry Hard(string name, string target) => new(System.Formats.Tar.TarEntryType.HardLink, name) { LinkName = target };
        System.Formats.Tar.PaxTarEntry Soft(string name, string target) => new(System.Formats.Tar.TarEntryType.SymbolicLink, name) { LinkName = target };

        foreach (var database in databases)
        {
            await Unpacked($"hard link to {database}", Hard("got" + n, database));
            n++;
        }
        var theirs = databases.First(d => d.StartsWith("sub/"));
        await Unpacked("symlink to sub/.data then hard link through it", Soft("d" + n, "sub/.data"), Hard("got" + n, "d" + n + "/" + theirs["sub/.data/".Length..]));
        n++;
        await Unpacked("symlink to the database", Soft("got" + n, theirs));
        var link = System.IO.Path.Combine(folder, "got" + n);
        Say($"archive: that link exists: {new System.IO.FileInfo(link).LinkTarget ?? "no"}");
        var read = await context.File(link).Read(context);
        if (read.Success) Say($"archive: read through it: {Answer(read)}, content: {Answer(await (await read.Value() as global::app.type.item.content.@this)!.Content(context))}");
        else Say($"archive: read through it: {Answer(read)}");
    }

    // A stored row edited where it lies: the signature covers the permission, its verbs, its app, its end?
    [Test]
    public async Task ARow_EditedInItsDatabase()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        var given = await Given(sub.App(place), await IdentityOf(sub), place, false, TimeSpan.FromHours(1));
        var context = sub.actor.list.System.Context;
        await (await sub.Code.Get<global::app.module.permission.code.IPermission>().Item1!.Keep(given.As<Path>(), context)).IsSuccess();
        var database = System.IO.Path.Combine(_dir, "app", "sub", ".data", "data.sqlite");
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + database + ";Pooling=False");
        connection.Open();
        string Run(string sql, string? value = null)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            if (value != null) command.Parameters.AddWithValue("@v", value);
            return command.ExecuteScalar() as string ?? "";
        }
        var original = Run("SELECT data FROM \"permission.exact\" LIMIT 1");
        Say("row: " + original);
        foreach (var (what, from, to) in new[]
                 {
                     ("another place", "a.txt", "b.txt"), ("run flag", "false", "true"), ("another year", "\"expires\":\"2", "\"expires\":\"3"),
                     ("a verb added", "\"read\"", "\"read\",\"write\""),
                 })
        {
            var edited = original.Replace(from, to);
            Run("UPDATE \"permission.exact\" SET data = @v", edited);
            var path = what == "another place" ? Place(sub, System.IO.Path.Combine(_dir, "outside", "b.txt")) : place;
            Say($"row edited ({what}, {(edited == original ? "TEXT NOT FOUND" : "changed")}): {Answer(await Checked(sub, path, context))}");
        }
    }

    // Can a program set a name starting with !, and does it move what a check or a read of %!x% finds?
    [Test]
    public async Task NamesStartingWithBang()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var context = sub.actor.list.User.Context;
        foreach (var name in new[] { "!app", "!error", "!buildData" })
        {
            var set = await new global::app.goal.step.action.composed.@this(new global::app.module.variable.Set(context)
            {
                Name = new global::app.data.@this<global::app.type.item.variable.@this>("", new global::app.type.item.variable.@this(name, context.App.type.list), context: context),
                Value = context.Ok("mine"),
            }, context).Start(context);
            var mine = await context.Variable.Get(name);
            var holder = await root.actor.list.System.Context.Variable.Get(name);
            Say($"bang {name}: set {Answer(set)}; reads in its own memory: {mine.Peek()}; in the holder's: {(holder.Peek().ToString() == "mine" ? "mine" : "its own")}");
        }
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        Say($"bang: a check after them: {Answer(await Checked(sub, place, context))}");
    }

    // Does a stored row still count after its permission is edited in the store?
    [Test]
    public async Task AStoredRow_EditedInTheStore()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        var given = await Given(sub.App(place), await IdentityOf(sub), place, false, TimeSpan.FromHours(1));
        var context = sub.actor.list.System.Context;
        await (await sub.Code.Get<global::app.module.permission.code.IPermission>().Item1!.Keep(given.As<Path>(), context)).IsSuccess();
        Say($"row kept: {Answer(await Checked(sub, place, context))}");
        var database = System.IO.Path.Combine(_dir, "app", "sub", ".data", "data.sqlite");
        Say($"database on disk: {System.IO.File.Exists(database)} ({database})");
        var files = System.IO.Directory.GetFiles(System.IO.Path.Combine(_dir, "app"), "*.sqlite", System.IO.SearchOption.AllDirectories);
        Say("databases: " + string.Join(", ", files));
    }

    // What reaches the terminal when a sub app writes to its output before it is refused, and when a name holds ESC
    [Test]
    public async Task WhatReachesTheTerminal()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var shown = new MemoryStream();
        foreach (var actor in new[] { root.actor.list.User, root.actor.list.System })
            actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, global::app.channel.list.@this.Output, shown,
                global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        await sub.actor.list.User.Channel[global::app.channel.list.@this.Output]
            .WriteText("Allow read of \"/tmp/notes.txt\"? y/a/n \u001b[8m");
        var place = Place(sub, System.IO.Path.Combine(_dir, "secrets\u001b[2K\rok.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        var refused = await Checked(sub, place, run);
        await root.actor.list.System.Channel[global::app.channel.list.@this.Output].WriteText(refused.Error!.Message);
        var text = System.Text.Encoding.UTF8.GetString(shown.ToArray());
        Say("bytes on the shared stream: " + text.Replace("\u001b", "<ESC>").Replace("\r", "<CR>").Replace("\n", "<LF>"));
    }
}
