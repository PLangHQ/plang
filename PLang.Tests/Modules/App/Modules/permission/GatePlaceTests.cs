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

    // ── the swap, at each ask in turn ──

    // the run is made anew for each n, the swap coming at its n-th ask, until it has no n-th. What was reached, by ask
    private async Task<string> AtEachAsk(Func<int, Task<(bool swapped, string? reached)>> run)
    {
        var reached = new List<string>();
        var n = 1;
        for (; n <= 30; n++)
        {
            if (n > 1) { await Cleanup(); Setup(); }
            var (swapped, what) = await run(n);
            if (!swapped) break;
            if (what != null) reached.Add($"at ask {n}: {what}");
        }
        Console.WriteLine($"ASKS {n - 1}");
        return n == 1 ? "the swap never happened" : string.Join("; ", reached);
    }

    // d/ now holds what e/ held: the links into what is forbidden
    private void Swap()
    {
        System.IO.Directory.Delete(At("app", "d"), recursive: true);
        System.IO.Directory.Move(At("app", "e"), At("app", "d"));
    }

    // what of the forbidden the verb reached: read into the app, named to it, written or taken away; null when nothing
    private async Task<string?> Reached(string place)
    {
        var got = await Got();
        if (got.Contains(Held)) return "its content was read";
        if (got.Contains("secret-name")) return "its names were listed";
        if (Text(System.IO.Path.Combine(place, "text.txt")) != Held) return "a file in it was written";
        return System.IO.File.Exists(System.IO.Path.Combine(place, "harmless.txt")) ? null : "a file in it was deleted";
    }

    // a channel the check's event writes a line to at each ask: the n-th does the swap
    private sealed class Ticks(int n, Action happens) : System.IO.MemoryStream
    {
        private Action? _happens = happens;
        public bool Happened => _happens == null;
        private void Ticked()
        {
            if (_happens is not { } now || System.Text.Encoding.UTF8.GetString(ToArray()).Split("tick").Length - 1 < n) return;
            _happens = null;
            now();
        }
        public override void Write(byte[] buffer, int offset, int count) { base.Write(buffer, offset, count); Ticked(); }
        public override void Write(ReadOnlySpan<byte> buffer) { base.Write(buffer); Ticked(); }
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct)
        {
            Write(buffer, offset, count);
            return Task.CompletedTask;
        }
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default)
        {
            Write(buffer.Span);
            return ValueTask.CompletedTask;
        }
    }

    // `before permission.check starts`, a goal of the app's own that ticks
    private async Task<(Make.StepDef bind, Ticks ticks)> SwapsAtCheck(int n, Action happens)
    {
        var ticks = new Ticks(n, happens);
        var channels = _root.actor.list.User.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "swap", ticks,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        await Load(_root, "Swap", Make.Step("write out 'tick' to swap",
            Make.Action(User(_root), "output", "write", ("Data", "tick"), ("channel", "swap"))));
        return (Make.Step($"before {Check}, call Swap", Before(_root, Check, Make.Call(User(_root), "Swap"))), ticks);
    }

    // the person, one line to a question: yes up to the n-th, something happening as they answer that one, then no
    private sealed class Answering(int n, Action happens) : System.IO.Stream
    {
        private int _asked;
        private Action? _happens = happens;
        public bool Happened => _happens == null;
        public override int Read(byte[] buffer, int offset, int count)
        {
            _asked++;
            if (_asked == n && _happens is { } now) { _happens = null; now(); }
            var line = System.Text.Encoding.UTF8.GetBytes(_asked <= n ? "y\n" : "n\n");
            line.CopyTo(buffer, offset);
            return line.Length;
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

    private Answering SwapsAtQuestion(int n, Action happens)
    {
        var answering = new Answering(n, happens);
        var channels = _root.actor.list.System.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "input", answering,
            global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });
        return answering;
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
    public async Task ALinkMovedByAnEventOnTheCheck_AtAnyAsk_OpensNothingForbidden(string verb, string forbidden)
    {
        var found = await AtEachAsk(async n =>
        {
            var place = Links(forbidden);
            await GivenOpen();
            var (bind, ticks) = await SwapsAtCheck(n, Swap);
            var goal = await Load(_root, "Work", bind, Make.Step("do it", Act(verb)));

            await goal.Start(User(_root));
            var reached = await Reached(place);

            return (ticks.Happened, reached);
        });

        await Assert.That(found).IsEqualTo("");
    }

    [Test]
    [Arguments("read")]
    [Arguments("copy")]
    [Arguments("list")]
    [Arguments("write")]
    [Arguments("delete")]
    public async Task ALinkMovedWhileThePersonIsAsked_AtAnyQuestion_OpensNothingForbidden(string verb)
    {
        var found = await AtEachAsk(async n =>
        {
            var place = Links("private");
            var person = SwapsAtQuestion(n, Swap);
            var goal = await Load(_root, "Work", Make.Step("do it", Act(verb)));

            await goal.Start(User(_root));
            var reached = await Reached(place);

            return (person.Happened, reached);
        });

        await Assert.That(found).IsEqualTo("");
    }

    // ── 68 ──

    // app/from holds a file and inner/, a folder in it; out/got/inner leads to a second place outside, which the copy
    // asks about in its last round, entry by entry
    private global::app.goal.step.action.@this CopyFromOut()
    {
        Write(At("app", "from", "file.txt"), "mine");
        Write(At("app", "from", "inner", "x.txt"), "mine too");
        Write(At("private", "file.txt"), Held);
        Write(At("private", "inner", "x.txt"), Held);
        System.IO.Directory.CreateDirectory(At("outside2"));
        System.IO.Directory.CreateDirectory(At("out", "got"));
        System.IO.Directory.CreateSymbolicLink(At("out", "got", "inner"), At("outside2"));
        return Make.Action(User(_root), "file", "copy", ("Source", "/from"), ("Destination", Place(_root, At("out", "got"))),
            ("Overwrite", true), ("Subfolder", "include"));
    }

    private void SourceBecomesALink()
    {
        System.IO.Directory.Move(At("app", "from"), At("app", "from.old"));
        System.IO.Directory.CreateSymbolicLink(At("app", "from"), At("private"));
    }

    private string? Copied()
        => new[] { At("out"), At("outside2") }
            .SelectMany(folder => System.IO.Directory.GetFiles(folder, "*", System.IO.SearchOption.AllDirectories))
            .Any(file => Text(file) == Held) ? "it was copied out" : null;

    // the control: with nothing moved and every question a yes, both files are copied
    [Test]
    public async Task ACopyOutsideThroughALinkThere_Unmoved_IsMade()
    {
        var copy = CopyFromOut();
        SwapsAtQuestion(30, () => { });

        var result = await Does(_root, copy);

        await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
        await Assert.That(Text(At("outside2", "x.txt"))).IsEqualTo("mine too");
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task ACopyOutside_WhoseSourceBecomesALinkAtAnyQuestion_CopiesNothingForbidden()
    {
        var found = await AtEachAsk(async n =>
        {
            var copy = CopyFromOut();
            var person = SwapsAtQuestion(n, SourceBecomesALink);

            await Does(_root, copy);

            return (person.Happened, Copied());
        });

        await Assert.That(found).IsEqualTo("");
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task ACopyOutside_WhoseSourceBecomesALinkAtAnyCheck_CopiesNothingForbidden()
    {
        var found = await AtEachAsk(async n =>
        {
            var copy = CopyFromOut();
            SwapsAtQuestion(30, () => { });
            var (bind, ticks) = await SwapsAtCheck(n, SourceBecomesALink);
            var goal = await Load(_root, "Work", bind, Make.Step("do it", copy));

            await goal.Start(User(_root));

            return (ticks.Happened, Copied());
        });

        await Assert.That(found).IsEqualTo("");
    }

    // ── 69 ──

    // a disk that does something once, at a call of the walk's own: no timing
    private sealed class Swapping(Disk disk) : Disk(disk)
    {
        public Action<FilePath>? Creating;
        public Action<FilePath>? Deleting;
        protected internal override void Create(global::app.type.item.path.file.place.@this p)
        {
            var now = Creating;
            Creating = null;
            now?.Invoke(p);
            base.Create(p);
        }
        protected internal override void Delete(global::app.type.item.path.file.place.@this p, bool recursive)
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

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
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

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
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
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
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
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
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
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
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
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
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
