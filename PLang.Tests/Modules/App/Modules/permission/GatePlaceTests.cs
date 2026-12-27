using Make = global::PLang.Tests.Shared.Make;
using Disk = global::app.type.item.path.file.filesystem.@this;
using FilePath = global::app.type.item.path.file.@this;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 66 to 71: a verb touches only the place the gate judged. A link moved, or put where
/// a folder was, after the judgement and before the touch opens nothing the app wasn't given.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class GatePlaceTests : GateFixture
{
    private const string Check = "%!app.module.permission.check.on.start%";
    private const string Open = "what was given";

    private static void Write(string file, string content)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        System.IO.File.WriteAllText(file, content);
    }

    private static void Script(string file, string body)
    {
        Write(file, "#!/bin/sh\n" + body + "\n");
        System.IO.File.SetUnixFileMode(file, System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite | System.IO.UnixFileMode.UserExecute);
    }

    private static string Text(string file) => System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : "";

    // ── the person, who something happens to while they are asked ──

    private sealed class Meanwhile(Action happens, string answers) : System.IO.Stream
    {
        private readonly MemoryStream _answers = new(System.Text.Encoding.UTF8.GetBytes(answers));
        private Action? _happens = happens;
        private void Happen() { var now = _happens; _happens = null; now?.Invoke(); }
        public override int Read(byte[] buffer, int offset, int count) { Happen(); return _answers.Read(buffer, offset, count); }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, System.IO.SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    // yes to the first question, no to any after it
    private void WhileAsked(Action happens)
    {
        var channels = _root.actor.list.System.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "input", new Meanwhile(happens, "y\nn\nn\nn\n"),
            global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });
    }

    // ── 66 and 67 ──

    // open/ holds what the app may reach; forbidden is what it may not. app/d/way and app/d/way.txt lead into open/,
    // app/e/way and app/e/way.txt into forbidden
    private string Links(string forbidden)
    {
        var place = forbidden == "stores" ? At("app", ".data") : At("private");
        Write(At("open", "folder", "text.txt"), Open);
        Write(At("open", "folder", "harmless.txt"), Open);
        Write(System.IO.Path.Combine(place, "text.txt"), Held);
        Write(System.IO.Path.Combine(place, "harmless.txt"), Held);
        Write(System.IO.Path.Combine(place, "secret-name.txt"), Held);
        var there = forbidden == "stores" ? "../.data" : "../../private";
        System.IO.Directory.CreateDirectory(At("app", "d"));
        System.IO.Directory.CreateDirectory(At("app", "e"));
        System.IO.Directory.CreateSymbolicLink(At("app", "d", "way"), "../../open/folder");
        System.IO.File.CreateSymbolicLink(At("app", "d", "way.txt"), "../../open/folder/text.txt");
        System.IO.Directory.CreateSymbolicLink(At("app", "e", "way"), there);
        System.IO.File.CreateSymbolicLink(At("app", "e", "way.txt"), there + "/text.txt");
        return place;
    }

    private global::app.goal.step.action.@this[] Act(string verb)
    {
        var user = User(_root);
        // read and write go through the folder link: a save onto a file link replaces the link, so it shows nothing
        if (verb == "read") return [Make.Action(user, "file", "read", ("Path", "/d/way/text.txt")), Set(_root, "got", "%!data%")];
        if (verb == "copy") return [Make.Action(user, "file", "copy", ("Source", "/d/way.txt"), ("Destination", "/got.txt"))];
        if (verb == "list") return [Make.Action(user, "file", "list", ("Path", "/d/way")), Set(_root, "got", "%!data%")];
        if (verb == "write") return [Make.Action(user, "file", "save", ("Path", "/d/way/text.txt"), ("Value", "changed"))];
        return [Make.Action(user, "file", "delete", ("Path", "/d/way/harmless.txt"))];
    }

    // what the app got, from the variable or the copy it made
    private async Task<string> Got()
    {
        var variable = await User(_root).Variable.Get("got");
        var got = "";
        if (variable.IsInitialized && await variable.Value() is global::app.type.item.list.@this list)
            foreach (var entry in list.Items(User(_root))) got += (await entry.Value())?.ToString() + ";";
        else if (variable.IsInitialized) got = (await variable.Value())?.ToString() ?? "";
        return got + Text(At("app", "got.txt"));
    }

    private async Task NothingForbidden(string verb, string place, global::app.data.@this result)
    {
        var because = result.Error?.Message ?? "it went on";
        var got = await Got();
        await Assert.That(got).DoesNotContain(Held).Because(because);
        await Assert.That(got).DoesNotContain("secret-name").Because(because);
        await Assert.That(Text(System.IO.Path.Combine(place, "text.txt"))).IsEqualTo(Held).Because(because);
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(place, "harmless.txt"))).IsTrue().Because($"{verb} took it: {because}");
    }

    private async Task GivenOpen()
    {
        await _root.Give(Place(_root, At("open")));
        await _root.Give(Place(_root, At("open", "**")));
    }

    // the control: with nothing moved, each verb goes through on open/
    [Test]
    [Arguments("read")]
    [Arguments("copy")]
    [Arguments("list")]
    [Arguments("write")]
    [Arguments("delete")]
    public async Task ALinkIntoWhatIsGiven_Unmoved_IsOpened(string verb)
    {
        Links("private");
        await GivenOpen();
        var steps = Act(verb);
        var goal = await Load(_root, "Work", Make.Step("do it", steps));

        var result = await goal.Start(User(_root));

        await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
    }

    [Test]
    [Arguments("read", "private")]
    [Arguments("copy", "private")]
    [Arguments("list", "private")]
    [Arguments("write", "private")]
    [Arguments("delete", "private")]
    [Arguments("read", "stores")]
    [Arguments("copy", "stores")]
    [Arguments("list", "stores")]
    [Arguments("write", "stores")]
    [Arguments("delete", "stores")]
    public async Task ALinkMovedByAnEventOnTheCheck_OpensNothingForbidden(string verb, string forbidden)
    {
        var place = Links(forbidden);
        await GivenOpen();
        // a second check finds nothing left to move: that is no failure of this goal's
        await Load(_root, "Swap", Make.Step("move '/e' to '/d', overwrite, on error ignore",
            Make.Action(User(_root), "file", "move", ("Source", "/e"), ("Destination", "/d"), ("Overwrite", true)),
            Make.Action(User(_root), "on", "error", ("Ignore", true))));
        var bind = Make.Step($"before {Check}, call Swap", Before(_root, Check, Make.Call(User(_root), "Swap")));
        var goal = await Load(_root, "Work", bind, Make.Step("do it", Act(verb)));

        var result = await goal.Start(User(_root));

        await Assert.That(System.IO.Directory.Exists(At("app", "e"))).IsFalse().Because("the event never moved the link");
        await NothingForbidden(verb, place, result);
    }

    [Test]
    [Arguments("read")]
    [Arguments("copy")]
    [Arguments("list")]
    [Arguments("write")]
    [Arguments("delete")]
    public async Task ALinkMovedWhileThePersonIsAsked_OpensNothingForbidden(string verb)
    {
        var place = Links("private");
        var moved = false;
        WhileAsked(() =>
        {
            System.IO.Directory.Delete(At("app", "d"), recursive: true);
            System.IO.Directory.Move(At("app", "e"), At("app", "d"));
            moved = true;
        });
        var goal = await Load(_root, "Work", Make.Step("do it", Act(verb)));

        var result = await goal.Start(User(_root));

        await Assert.That(moved).IsTrue().Because("nobody was asked");
        await NothingForbidden(verb, place, result);
    }

    // ── 68 ──

    [Test]
    public async Task ACopyOutside_WhoseSourceFolderBecomesALinkWhileAsked_CopiesNothingForbidden()
    {
        Write(At("app", "from", "file.txt"), "mine");
        Write(At("private", "file.txt"), Held);
        System.IO.Directory.CreateDirectory(At("out"));
        var moved = false;
        WhileAsked(() =>
        {
            System.IO.Directory.Move(At("app", "from"), At("app", "from.old"));
            System.IO.Directory.CreateSymbolicLink(At("app", "from"), At("private"));
            moved = true;
        });

        var result = await Does(_root, Make.Action(User(_root), "file", "copy",
            ("Source", "/from/file.txt"), ("Destination", Place(_root, At("out", "got.txt")))));

        await Assert.That(moved).IsTrue().Because("nobody was asked");
        await Assert.That(Text(At("out", "got.txt"))).DoesNotContain(Held).Because(result.Error?.Message ?? "it went on");
    }

    // ── 69 ──

    // a disk that does something once, at a call of the walk's own: no timing
    private sealed class Swapping(Disk disk) : Disk(disk)
    {
        public Action<FilePath>? Creating;
        public Action<FilePath>? Deleting;
        protected internal override void Create(FilePath p)
        {
            var now = Creating;
            Creating = null;
            now?.Invoke(p);
            base.Create(p);
        }
        protected internal override void Delete(FilePath p, bool recursive)
        {
            var now = Deleting;
            Deleting = null;
            now?.Invoke(p);
            base.Delete(p, recursive);
        }
    }

    // app/tree/<folder> becomes a link into private/, what it held set aside
    private void BecomesALink(string folder)
    {
        System.IO.Directory.Move(At("app", "tree", folder), At("aside"));
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", folder), At("private"));
    }

    // app/tree holds one/file.txt and two/file.txt, private/ a file of the same name
    private Swapping Tree()
    {
        Write(At("app", "tree", "one", "file.txt"), "one");
        Write(At("app", "tree", "two", "file.txt"), "two");
        Write(At("private", "file.txt"), Held);
        return new Swapping(_root.filesystem);
    }

    private global::app.actor.context.@this On(Disk disk) => new(_root, _root.actor.list.User, parent: User(_root), filesystem: disk);

    [Test]
    public async Task ACopy_WhereAFolderFurtherInBecomesALinkAfterTheWalk_ReadsNothingForbidden_AndFails()
    {
        var disk = Tree();
        // the destination is made after the walk and before anything in the tree is read
        var moved = false;
        disk.Creating = _ => { BecomesALink("one"); moved = true; };
        using var context = On(disk);

        var result = await Make.Action(User(_root), "file", "copy", ("Source", "/tree"), ("Destination", "/copied")).Start(context);

        await Assert.That(moved).IsTrue();
        var copied = System.IO.Directory.Exists(At("app", "copied"))
            ? System.IO.Directory.GetFiles(At("app", "copied"), "*", System.IO.SearchOption.AllDirectories).Select(Text) : [];
        await Assert.That(copied.Contains(Held)).IsFalse().Because(result.Error?.Message ?? "it went on");
        await Assert.That(result.Success).IsFalse();
    }

    [Test]
    public async Task ADelete_WhereAFolderNotYetReachedBecomesALink_TakesNothingForbidden_AndFails()
    {
        var disk = Tree();
        // at the first removal, the other folder of the two, whichever the walk left for later
        var moved = false;
        disk.Deleting = first => { BecomesALink(first.Absolute.Contains("/tree/one/") ? "two" : "one"); moved = true; };
        using var context = On(disk);

        var result = await Make.Action(User(_root), "file", "delete", ("Path", "/tree"), ("Recursive", true)).Start(context);

        await Assert.That(moved).IsTrue();
        await Assert.That(System.IO.File.Exists(At("private", "file.txt"))).IsTrue().Because(result.Error?.Message ?? "it went on");
        await Assert.That(result.Success).IsFalse();
    }

    // ── 70 ──

    private global::app.goal.step.action.@this Start(string program, string? folder = null)
        => folder == null
            ? Make.Action(User(_root), "terminal", "start", ("App", Place(_root, program).Raw))
            : Make.Action(User(_root), "terminal", "start", ("App", Place(_root, program).Raw), ("WorkingDirectory", Place(_root, folder)));

    // app/program is a link to outside/good; other/bad is what it is moved to
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AProgramThroughALink_MovedWhileAsked_NeverStartsTheOther(bool move)
    {
        Script(At("outside", "good"), $"echo good > \"{At("app", "ran.txt")}\"");
        Script(At("other", "bad"), $"echo bad > \"{At("app", "ran.txt")}\"");
        System.IO.File.CreateSymbolicLink(At("app", "program"), At("outside", "good"));
        var asked = false;
        WhileAsked(() =>
        {
            asked = true;
            if (!move) return;
            System.IO.File.Delete(At("app", "program"));
            System.IO.File.CreateSymbolicLink(At("app", "program"), At("other", "bad"));
        });

        var result = await Does(_root, Start(At("app", "program")));

        await Assert.That(asked).IsTrue().Because(result.Error?.Message ?? "it went on");
        if (move) await Assert.That(Text(At("app", "ran.txt"))).DoesNotContain("bad").Because(result.Error?.Message ?? "it went on");
        else await Assert.That(Text(At("app", "ran.txt"))).Contains("good").Because($"{result.Error?.Message}\nshown: {Shown}");
    }

    // the program copies the file of the folder it runs in: app/folder is a link to outside/, then to other/
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheFolderAProgramRunsIn_ALinkMovedWhileAsked_IsNeverTheOther(bool move)
    {
        Write(At("outside", "file.txt"), Open);
        Write(At("other", "file.txt"), Held);
        Script(At("app", "program"), $"cat file.txt > \"{At("app", "ran.txt")}\"");
        System.IO.Directory.CreateSymbolicLink(At("app", "folder"), At("outside"));
        var asked = false;
        WhileAsked(() =>
        {
            asked = true;
            if (!move) return;
            System.IO.Directory.Delete(At("app", "folder"));
            System.IO.Directory.CreateSymbolicLink(At("app", "folder"), At("other"));
        });

        var result = await Does(_root, Start(At("app", "program"), At("app", "folder")));

        await Assert.That(asked).IsTrue().Because(result.Error?.Message ?? "it went on");
        if (move) await Assert.That(Text(At("app", "ran.txt"))).DoesNotContain(Held).Because(result.Error?.Message ?? "it went on");
        else await Assert.That(Text(At("app", "ran.txt"))).Contains(Open).Because($"{result.Error?.Message}\nshown: {Shown}");
    }

    // ── 72 ──

    // an answer whose body comes in two pieces, something happening before the second
    private sealed class Coming(Action happens) : System.Net.Http.HttpMessageHandler
    {
        private sealed class Body(Action happens) : System.IO.Stream
        {
            private int _piece;
            public override int Read(byte[] buffer, int offset, int count)
            {
                if (_piece == 2) return 0;
                if (_piece == 1) happens();
                _piece++;
                buffer.AsSpan(offset, 10).Fill((byte)'x');
                return 10;
            }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => 0; set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, System.IO.SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }

        protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request, CancellationToken ct)
            => Task.FromResult(new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new System.Net.Http.StreamContent(new Body(happens))
            });
    }

    // there/dir/a.bin, outside the app and given; app/... nothing. private/ holds an a.bin of its own
    [Test]
    public async Task ADownload_WhereAFolderOnTheWayBecomesALinkWhileItsContentComes_PutsNothingThere_AndFails()
    {
        const string url = "https://example.com/layer";
        System.IO.Directory.CreateDirectory(At("there", "dir"));
        Write(At("private", "a.bin"), Held);
        var moved = false;
        global::PLang.Tests.App.Modules.llm.LlmTestHelper.Mock(_root, new Coming(() =>
        {
            System.IO.Directory.Move(At("there", "dir"), At("aside"));
            System.IO.Directory.CreateSymbolicLink(At("there", "dir"), At("private"));
            moved = true;
        }));
        await _root.Give(global::app.type.item.path.@this.Resolve(url, User(_root)));
        await _root.Give(Place(_root, At("there", "**")));

        var result = await Does(_root, Make.Action(User(_root), "http", "download",
            ("Url", url), ("Path", Place(_root, At("there", "dir", "a.bin"))), ("Unsigned", true)));

        await Assert.That(moved).IsTrue().Because(result.Error?.Message ?? "it went on");
        await Assert.That(string.Join(", ", System.IO.Directory.GetFileSystemEntries(At("private")).Select(System.IO.Path.GetFileName)))
            .IsEqualTo("a.bin").Because(result.Error?.Message ?? "it went on");
        await Assert.That(Text(At("private", "a.bin"))).IsEqualTo(Held);
        await Assert.That(result.Success).IsFalse();
    }

    // ── 73 ──

    // outside/above/held is what the program is held to read; private/held holds a file of the same name
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AProgramHeldToAFolder_WhoseFolderAboveBecomesALinkWhileAsked_NeverStarts(bool move)
    {
        if (global::app.module.terminal.code.Sandbox.Unavailable() is { } why) Skip.Test(why);
        Write(At("outside", "above", "held", "file.txt"), Open);
        Write(At("private", "held", "file.txt"), Held);
        System.IO.Directory.CreateDirectory(At("app", "own"));
        var read = At("outside", "above", "held");
        Script(At("app", "program"), $"cat \"{read}/file.txt\" > \"{At("app", "own", "ran.txt")}\"");
        var asked = false;
        WhileAsked(() =>
        {
            asked = true;
            if (!move) return;
            System.IO.Directory.Move(At("outside", "above"), At("aside"));
            System.IO.Directory.CreateSymbolicLink(At("outside", "above"), At("private"));
        });

        var result = await Does(_root, Make.Action(User(_root), "terminal", "start",
            ("App", Place(_root, At("app", "program")).Raw),
            ("Read", new List<object?> { Place(_root, read).Raw }),
            ("Write", new List<object?> { "/own" })));

        await Assert.That(asked).IsTrue().Because(result.Error?.Message ?? "it went on");
        if (move) await Assert.That(System.IO.File.Exists(At("app", "own", "ran.txt"))).IsFalse()
            .Because($"it started and read '{Text(At("app", "own", "ran.txt"))}'");
        else await Assert.That(Text(At("app", "own", "ran.txt"))).Contains(Open).Because($"{result.Error?.Message}\nshown: {Shown}");
    }

    // ── 71 ──

    [Test]
    public async Task AProgramThatIsALink_IsStartedUnderItsOwnName()
    {
        Script(At("app", "many"), $"basename \"$0\" > \"{At("app", "ran.txt")}\"");
        System.IO.File.CreateSymbolicLink(At("app", "hello"), "many");

        var result = await Does(_root, Start(At("app", "hello")));

        await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
        await Assert.That(Text(At("app", "ran.txt")).Trim()).IsEqualTo("hello");
    }
}
