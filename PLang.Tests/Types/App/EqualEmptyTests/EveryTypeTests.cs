using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;
using Operator = global::app.data.Operator;
using Comparison = global::app.data.Comparison;
using item = global::app.type.item;

namespace PLang.Tests.App.EqualEmptyTests;

// What "empty" and "equal" mean, asked of every plang type. A type is in one of two lists: it has a value here (one with
// nothing in it, one with something), or it is a structure of the runtime's, which is never empty. A new type is in
// neither, and fails until it is put in one.
public class EveryTypeTests : System.IAsyncDisposable
{
    private readonly string _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-empty-" + System.Guid.NewGuid().ToString("N")[..8]);
    private readonly HttpTestServer _server = new();
    private global::app.@this? _app;

    // signs as a run does, not through the test's stand-in: for a value that is sent to another app
    internal bool Signs { get; init; }

    internal string RootPath => _root;

    internal global::app.@this App => _app ??= Signs
        ? global::PLang.Tests.Root.App(_root)
        : global::PLang.Tests.Root.App(_root).Testing();
    internal global::app.actor.context.@this Ctx => App.actor.list.User.Context;

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        if (_app != null) await _app.DisposeAsync();
        _server.Dispose();
        if (System.IO.Directory.Exists(_root)) System.IO.Directory.Delete(_root, true);
    }

    // The types with a value here. A structure's name goes in Structures.
    internal static readonly string[] Values =
    [
        "null", "text", "tag", "app.type.item.prose", "sensitive", "list", "dict", "binary", "base64", "directory",
        "file", "url", "number", "bool", "date", "datetime", "time", "duration", "guid", "choice", "path",
        "size", "culture", "status", "image", "table", "row", "code", "archive", "snapshot", "app.parent",
        "app.type.item.property.list", "webserver.proxy", "webserver.origin", "app.module.webserver.type.name.list",
    ];

    private static readonly string[] Structures =
    [
        "app", "warning", "type", "node", "app.type.node.root", "item", "wire", "variable",
        "app.type.item.size.setting", "signature", "app.type.item.signature.list", "app.type.item.signature.contract", "encryption", "setting", "app.type.item.setting.module",
        "app.type.item.setting.action", "parallel", "app.type.item.note",
        "app.type.item.note.line", "app.type.item.kind.json.setting", "input", "modifier",
        "app.type.item.input.modifier.list", "app.type.item.duration.setting", "key", "column", "content", "clipboard",
        "clr", "test", "timing", "app.test.setting", "app.test.node", "task", "app.task.list", "store",
        "app.store.sqlite", "shortcut", "app.setting", "app.parent.goal", "module", "window",
        "app.module.window.type.window.list", "process", "app.module.terminal.setting", "app.module.signing.setting",
        "screen", "element", "app.module.screen.type.element.list", "app.module.screen.setting", "permission", "ask",
        "app.module.math.setting", "app.module.math.setting.equal", "tool.call", "message", "limit", "exchange",
        "conversation", "app.module.llm.setting", "query", "identity", "encryption.key", "app.module.identity.setting", "redirect",
        "progress", "entity", "app.module.debug", "app.module.debug.setting", "app.module.debug.setting.llm",
        "app.module.debug.setting.length", "hash", "code.dll", "code.dll.loaded", "code.dll.added", "app.module.build",
        "app.module.build.setting", "cursor", "app.module.browser.type.cdp", "app.module.browser.type.cdp.session",
        "browser", "held", "app.module.archive.setting", "app.module.crypto.setting", "app.module.crypto.setting.argon2id", "app.module.crypto.setting.encryption", "app.module.key.setting",
        "app.module.db.setting", "app.module.db.setting.open", "db.source", "db.set", "db.name", "goal", "step", "action", "app.goal.pattern",
        "app.goal.list.setting", "event", "app.event.setting", "on", "app.event.list", "app.event.inherited",
        "app.event.code", "app.event.clause", "app.event.call", "error", "app.error.validation", "channel",
        "app.channel.setting", "app.channel.list", "format", "app.call", "app.call.step", "app.call.setting",
        "app.call.setting.frame", "app.call.setting.diff", "app.call.list", "app.call.isolated", "app.call.goal",
        "app.call.composed", "app.call.binding", "app.call.action", "app.call.clause","actor", "app.actor.context.trace",
        "app.module.llm.decider.setting", "webserver", "route.address",
        "webserver.path", "webserver.request", "webserver.request.pattern", "webserver.ip",
        "app.module.webserver.type.request.part", "app.module.webserver.setting","app.module.webserver.setting.stop",
        "app.module.webserver.setting.request", "app.module.webserver.setting.http", "app.module.webserver.setting.connection",
        "app.module.webserver.type.webserver.list", "webserver.http",
        "webserver.route", "webserver.route.list", "webserver.metric", "webserver.metric.span",
        "app.module.webserver.type.route.goal", "app.module.webserver.type.route.static",
    ];

    [Test]
    public async Task EveryType_IsInOneOfTheLists()
    {
        var missing = App.type.list.Types.Select(type => type.Name)
            .Where(name => !Values.Contains(name) && !Structures.Contains(name)).ToList();
        await Assert.That(string.Join(", ", missing)).IsEqualTo("");
    }

    // ---------- row 8: is it empty ----------

    private Data Held(object? value) => new("x", value, context: Ctx);

    private async Task<Data> Born(string type, object raw)
    {
        var born = await App.type.list[type].Create(raw, Ctx);
        await Assert.That(born.Success).IsTrue().Because($"{type}: {born.Error?.Message}");
        return born;
    }

    private global::app.type.item.path.@this At(string name, string content)
    {
        var full = System.IO.Path.Combine(_root, name);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
        System.IO.File.WriteAllText(full, content);
        return global::app.type.item.path.@this.Resolve(name, Ctx);
    }

    private Data File(string name, string content) => Held(new item.file.@this(At(name, content), Ctx));

    // a url on this machine, the app given leave to read it
    private async Task<Data> Url(string content, string mime)
    {
        var path = global::app.type.item.path.@this.Resolve(
            _server.MapStoredBody(System.Text.Encoding.UTF8.GetBytes(content), mime), Ctx);
        await App.Give(path);
        return Held(new item.url.@this(path, Ctx));
    }

    private Data Folder(string name, bool filled)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_root, name));
        if (filled) At(name + "/a.txt", "a");
        return Held(new item.directory.@this(global::app.type.item.path.@this.Resolve(name, Ctx), App.type.list["directory"]));
    }

    private Data Image(byte[] bytes) => Held(new item.image.@this(bytes, App.type.list["image"]));

    // a table with a column "name" and a row, or with neither
    private global::app.type.table.@this Table(bool filled)
        => filled ? global::PLang.Tests.Shared.Make.Table(Ctx, ["name"], ["Ada"]) : global::PLang.Tests.Shared.Make.Table(Ctx, []);

    private Data Code(string source) => Held(new global::app.type.code.@this(source, "py", App.type.list["code"]));

    // held in memory, as `pack` answers it
    private Data Archive(byte[] bytes) => Held(new global::app.module.archive.type.archive.@this(bytes,
        new global::app.module.archive.type.archive.held.@this(
            App.type.list[typeof(global::app.module.archive.type.archive.held.@this)], "file"),
        App.type.list["archive"].Kinded("gzip")));

    // what a program added to a thing
    private Data Property(bool filled)
    {
        var property = new item.property.list.@this(App.type.list["app.type.item.property.list"]);
        if (filled) property.Add("a", Held(1L));
        return Held(property);
    }

    private Data Choice(string name)=> Held(new item.choice.@this<Operator>(new Operator(name),
        App.type.list[typeof(item.choice.@this<Operator>)]));

    // A value of the type: the one with nothing in it, or the one with something. A type that is never empty still has
    // two: its zero and another, so row 9 has two that differ.
    internal async Task<Data> Value(string type, bool filled) => type switch
    {
        "null" => Held(null),
        "text" => Held(filled ? "a" : ""),
        "tag" => Held(new item.tag.@this(filled ? "a" : "", App.type.list["tag"])),
        "app.type.item.prose" => Held(filled
            ? new item.prose.@this(App.type.list["app.type.item.prose"], "a")
            : new item.prose.@this(App.type.list["app.type.item.prose"])),
        "sensitive" => Held(new item.sensitive.@this(filled ? "a" : "", App.type.list["sensitive"])),
        "list" => Held(filled ? new System.Collections.Generic.List<object> { 1L } : new System.Collections.Generic.List<object>()),
        "dict" => Held(filled
            ? new System.Collections.Generic.Dictionary<string, object?> { ["a"] = 1L }
            : new System.Collections.Generic.Dictionary<string, object?>()),
        "binary" => Held(filled ? new byte[] { 1 } : System.Array.Empty<byte>()),
        "base64" => Held(new item.base64.@this(filled ? "AQ==" : "", App.type.list["base64"])),
        "directory" => Folder(filled ? "full" : "bare", filled),
        "file" => File(filled ? "full.txt" : "bare.txt", filled ? "a" : ""),
        "url" => await Url(filled ? "a" : "", "text/plain"),
        "number" => Held(filled ? 5L : 0L),
        "bool" => Held(filled),
        "date" => Held(filled ? new System.DateOnly(2026, 1, 2) : default),
        "datetime" => Held(filled ? new System.DateTimeOffset(2026, 1, 2, 3, 4, 5, System.TimeSpan.Zero) : default),
        "time" => Held(filled ? new System.TimeOnly(3, 4) : default),
        "duration" => Held(filled ? System.TimeSpan.FromMinutes(10) : System.TimeSpan.Zero),
        "guid" => Held(filled ? System.Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301") : System.Guid.Empty),
        "choice" => Choice(filled ? "==" : "!="),
        "path" => Held(global::app.type.item.path.@this.Resolve(filled ? "a.txt" : "b.txt", Ctx)),
        "image" => Image(filled ? [137, 80, 78, 71, 13, 10, 26, 10] : []),
        "table" => Held(filled ? Table(true) : global::PLang.Tests.Shared.Make.Table(Ctx, ["name"])),
        "row" => Held(Table(filled).Column.Row(filled ? ["Ada"] : [])),
        "code" => Code(filled ? "print(1)" : ""),
        "archive" => Archive(filled ? [1] : []),
        "snapshot" => Held(new global::app.snapshot.@this(filled ? (await Value("dict", filled: true)).Peek() : null, Ctx)),
        "app.parent" => Held(new global::app.parent.@this(App.type.list["app.parent"])
            { Link = filled ? _ => Task.CompletedTask : null }),
        "app.type.item.property.list" => Property(filled),
        // it is abstract: a value of it is one of its kinds
        "app.module.webserver.type.name.list" => await Value("webserver.proxy", filled),
        "webserver.proxy" => await Born(type, filled ? "10.0.0.0/8" : (await Value("list", filled: false)).Peek()!),
        "webserver.origin" => await Born(type, filled ? "https://app.plang.test" : (await Value("list", filled: false)).Peek()!),
        "size" => Held(item.size.@this.Create(filled ? 5 : 0, Ctx)),
        "culture" => await Born("culture", filled ? "is-IS" : "en-US"),
        "status" => await Born("status", filled ? 404 : 200),
        _ => throw new System.NotSupportedException(type),
    };

    private async Task IsEmpty(Data value, bool expected)
    {
        var answer = await new Operator("isempty").Evaluate(value, null, Ctx);
        await Assert.That(answer.Success).IsTrue().Because(answer.Error?.Message ?? "");
        await Assert.That(answer.ToBoolean()).IsEqualTo(expected);
    }

    [Test]
    [Arguments("null")]
    [Arguments("text")]
    [Arguments("tag")]
    [Arguments("app.type.item.prose")]
    [Arguments("sensitive")]
    [Arguments("list")]
    [Arguments("dict")]
    [Arguments("binary")]
    [Arguments("base64")]
    [Arguments("directory")]
    [Arguments("file")]
    [Arguments("url")]
    [Arguments("image")]
    [Arguments("table")]
    [Arguments("row")]
    [Arguments("code")]
    [Arguments("archive")]
    [Arguments("snapshot")]
    [Arguments("app.parent")]
    [Arguments("app.type.item.property.list")]
    [Arguments("webserver.proxy")]
    [Arguments("webserver.origin")]
    public async Task NothingInIt_IsEmpty(string type) => await IsEmpty(await Value(type, filled: false), true);

    [Test]
    [Arguments("text")]
    [Arguments("tag")]
    [Arguments("app.type.item.prose")]
    [Arguments("sensitive")]
    [Arguments("list")]
    [Arguments("dict")]
    [Arguments("binary")]
    [Arguments("base64")]
    [Arguments("directory")]
    [Arguments("file")]
    [Arguments("url")]
    [Arguments("image")]
    [Arguments("table")]
    [Arguments("row")]
    [Arguments("code")]
    [Arguments("archive")]
    [Arguments("snapshot")]
    [Arguments("app.parent")]
    [Arguments("app.type.item.property.list")]
    [Arguments("webserver.proxy")]
    [Arguments("webserver.origin")]
    public async Task SomethingInIt_IsNotEmpty(string type) => await IsEmpty(await Value(type, filled: true), false);

    // Everything else is never empty: its zero, and another of it.
    [Test]
    [Arguments("number")]
    [Arguments("bool")]
    [Arguments("date")]
    [Arguments("datetime")]
    [Arguments("time")]
    [Arguments("duration")]
    [Arguments("guid")]
    [Arguments("choice")]
    [Arguments("path")]
    [Arguments("size")]
    [Arguments("culture")]
    [Arguments("status")]
    public async Task AnyOtherValue_IsNeverEmpty(string type)
    {
        await IsEmpty(await Value(type, filled: false), false);
        await IsEmpty(await Value(type, filled: true), false);
    }

    // With headers or without, a table is empty when it has no rows.
    [Test]
    public async Task ATableWithNoHeadersAndNoRows_IsEmpty() => await IsEmpty(Held(Table(false)), true);

    // What is only known once opened.
    [Test]
    public async Task ATextThatFillsItselfWithNothing_IsEmpty()
    {
        await Ctx.Variable.Set("a", "");
        await IsEmpty(global::PLang.Tests.Shared.Make.Built(Ctx, "x", "%a%"), true);
    }

    // file and url: no bytes, else what its content answers.
    [Test]
    [Arguments("none.json", "", true)]
    [Arguments("list.json", "[]", true)]
    [Arguments("dict.json", "{}", true)]
    [Arguments("one.json", "[1]", false)]
    public async Task AFile_WithBytes_AnswersAsItsContentDoes(string name, string content, bool empty)
        => await IsEmpty(File(name, content), empty);

    // A structure says nothing of its own about being empty: none overrides item's answer. (item declares it, and is no override.)
    [Test]
    public async Task AStructure_HasNoAnswerOfItsOwn()
    {
        var says = App.type.list.Types.Where(type => Structures.Contains(type.Name) && type.ClrType != null)
            .Where(type => type.ClrType!.GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.DeclaredOnly)
                .Any(method => method.Name == "IsEmpty" && method.GetBaseDefinition().DeclaringType != method.DeclaringType))
            .Select(type => type.Name);
        await Assert.That(string.Join(", ", says)).IsEqualTo("");
    }

    // ---------- row 9: equal ----------

    // Row 9 goes over the types with an Equals of their own. One with only an Order (list, dict, image, base64, a hash,
    // a signature, a sensitive value, unread json) is, to .NET, the object it is, and is not asked.
    private static readonly string[] OwnEquals =
    [
        "null", "text", "tag", "binary", "number", "bool", "date", "datetime", "time", "duration", "guid", "choice",
        "path", "size", "status", "code",
    ];

    // A new type that says what equals it is asked here.
    [Test]
    public async Task EveryValueWithItsOwnEquals_IsAskedInRow9()
    {
        var unasked = new System.Collections.Generic.List<string>();
        foreach (var type in Values.Where(type => !OwnEquals.Contains(type)))
        {
            var clr = (await Value(type, filled: true)).Peek().GetType();
            var declarer = clr.GetMethod("Equals", [typeof(object)])!.DeclaringType;
            if (declarer != typeof(object) && declarer != typeof(item.@this)) unasked.Add(type);
        }
        await Assert.That(string.Join(", ", unasked)).IsEqualTo("");
    }

    // Two made the same way are equal to .NET, both ways, with one hash, and a step says what .NET says.
    [Test]
    [Arguments("null")]
    [Arguments("text")]
    [Arguments("tag")]
    [Arguments("binary")]
    [Arguments("number")]
    [Arguments("bool")]
    [Arguments("date")]
    [Arguments("datetime")]
    [Arguments("time")]
    [Arguments("duration")]
    [Arguments("guid")]
    [Arguments("choice")]
    [Arguments("path")]
    [Arguments("size")]
    [Arguments("status")]
    [Arguments("code")]
    public async Task TwoEqualOnes_AgreeEveryWay(string type)
    {
        var x = (await Value(type, filled: true)).Peek();
        var y = (await Value(type, filled: true)).Peek();

        await Assert.That(x.Equals(y)).IsTrue();
        await Assert.That(y.Equals(x)).IsTrue();
        await Assert.That(y.GetHashCode()).IsEqualTo(x.GetHashCode());
        await Assert.That(await Order(x, y)).IsEqualTo(Comparison.Equal);
    }

    // The type's own Order, over the values as they are held: a Data's compare would open them first.
    private async Task<Comparison> Order(object x, object y) => await ((item.@this)x).Compare((item.@this)y, Ctx);

    [Test]
    [Arguments("text")]
    [Arguments("tag")]
    [Arguments("binary")]
    [Arguments("number")]
    [Arguments("bool")]
    [Arguments("date")]
    [Arguments("datetime")]
    [Arguments("time")]
    [Arguments("duration")]
    [Arguments("guid")]
    [Arguments("choice")]
    [Arguments("path")]
    [Arguments("size")]
    [Arguments("status")]
    [Arguments("code")]
    public async Task TwoThatDiffer_AreEqualNowhere(string type)
    {
        var x = (await Value(type, filled: true)).Peek();
        var y = (await Value(type, filled: false)).Peek();

        await Assert.That(x.Equals(y)).IsFalse();
        await Assert.That(y.Equals(x)).IsFalse();
        await Assert.That(await Order(x, y)).IsNotEqualTo(Comparison.Equal);
    }

    // .NET's Equals takes its own type only: not another type, not a raw C# string and not C#'s null. So it answers the
    // same both ways for any two.
    [Test]
    public async Task Equals_AnswersTheSameBothWays()
    {
        var file = global::app.type.item.path.@this.Resolve("a.txt", Ctx);
        var values = new System.Collections.Generic.List<(string name, object value)>
        {
            ("text ==", (await Born("text", "==")).Peek()),
            ("text 5", (await Born("text", "5")).Peek()),
            ("text of a path", (await Born("text", file.Absolute)).Peek()),
            ("text md", (await Born("text", "md")).Peek()),
            ("C# string ==", "=="),
            ("C# string of a path", file.Absolute),
            ("C# string md", "md"),
            ("kind md", App.type.list.Format("md")!),
        };
        foreach (var type in OwnEquals.Where(type => type != "text"))
            values.Add((type, (await Value(type, filled: true)).Peek()));

        var lopsided = (from a in values
                        from b in values
                        where a.value is item.@this || a.name == "kind md"
                        where a.value.Equals(b.value) != b.value.Equals(a.value)
                        select $"{a.name} equals {b.name}: {a.value.Equals(b.value)}, and back {b.value.Equals(a.value)}").ToList();
        lopsided.AddRange(values.Where(a => a.value is item.@this && a.value.Equals(null)).Select(a => $"{a.name} equals C#'s null"));

        await Assert.That(string.Join("; ", lopsided)).IsEqualTo("");
    }

    // A choice is its name: two of one set with the same name are equal, whatever case, with one hash.
    [Test]
    public async Task TwoChoicesOfOneName_AreEqual_WhateverCase()
    {
        Data Of(string word) => Held(new item.choice.@this<Word>(new Word(word), App.type.list["choice"]));
        var (lower, upper, other) = (Of("open"), Of("OPEN"), Of("shut"));
        var x = lower.Peek();
        var y = upper.Peek();

        await Assert.That(x.Equals(y)).IsTrue();
        await Assert.That(y.Equals(x)).IsTrue();
        await Assert.That(y.GetHashCode()).IsEqualTo(x.GetHashCode());
        await Assert.That(await Order(x, y)).IsEqualTo(Comparison.Equal);
        await Assert.That(x.Equals(other.Peek())).IsFalse();
    }

    // a set's value that is only its name, and has no Equals of its own
    [global::app.Attributes.PlangType("word"), global::app.Attributes.Choice]
    private sealed class Word(string word)
    {
        // a closed set, as a choice's must be: the test assembly is loaded whole by another test
        [global::app.Attributes.Choices]
        public static string[] Choices(global::app.actor.context.@this? context) => ["open", "shut"];

        public override string ToString() => word;
    }

    // A step still makes the text the other side's type before it asks. (Green today.)
    [Test]
    public async Task AStep_TextAgainstAnotherType_IsStillEqual()
    {
        await Assert.That(await Held("5").Compare(Held(5L))).IsEqualTo(Comparison.Equal);
        await Assert.That(await Choice("==").Compare(Held("=="))).IsEqualTo(Comparison.Equal);
    }

    // A received page is code, and is asked as the text it is: whatever the case, from either side, and by another page.
    [Test]
    [Arguments("contains", "made-up PAGE", true)]
    [Arguments("contains", "", true)]
    [Arguments("contains", "another", false)]
    [Arguments("notcontains", "another", true)]
    [Arguments("startswith", "<P>", true)]
    [Arguments("startswith", "made", false)]
    [Arguments("endswith", "</p>", true)]
    [Arguments("endswith", "made", false)]
    [Arguments("==", "<p>A made-up page</p>", true)]
    [Arguments("==", "<p>", false)]
    [Arguments("!=", "<p>", true)]
    public async Task AReceivedPage_IsAskedAsItsText(string @operator, string asked, bool expected)
    {
        var page = await Url("<p>a made-up page</p>", "text/html");
        await Assert.That((await page.Value())!.Type.Name).IsEqualTo("code");

        var answer = await new Operator(@operator).Evaluate(page, Held(asked), Ctx);
        await Assert.That(answer.Success).IsTrue().Because(answer.Error?.Message ?? "");
        await Assert.That(answer.ToBoolean()).IsEqualTo(expected);

        // the text it is asked with may be a page too
        if (asked.Length == 0) return;
        answer = await new Operator(@operator).Evaluate(page, await Url(asked, "text/html"), Ctx);
        await Assert.That(answer.Success).IsTrue().Because(answer.Error?.Message ?? "");
        await Assert.That(answer.ToBoolean()).IsEqualTo(expected);

        if (@operator is not ("==" or "!=")) return;
        answer = await new Operator(@operator).Evaluate(Held(asked), page, Ctx);
        await Assert.That(answer.Success).IsTrue().Because(answer.Error?.Message ?? "");
        await Assert.That(answer.ToBoolean()).IsEqualTo(expected);
    }

    [Test]
    [Arguments("<p>a</p>", false)]
    [Arguments("", true)]
    public async Task AReceivedPage_IsEmptyWhenItHasNoCharacters(string page, bool expected) => await IsEmpty(await Url(page, "text/html"), expected);

    // A structure that says what equals it also says its hash. (Green today.)
    [Test]
    public async Task AStructureWithItsOwnEquals_HasItsOwnHash()
    {
        static System.Type? Declarer(System.Type type, string name, System.Type[] parameters)
            => type.GetMethod(name, parameters)?.DeclaringType;

        var half = App.type.list.Types.Where(type => Structures.Contains(type.Name) && type.ClrType != null)
            .Where(type => (Declarer(type.ClrType!, "Equals", [typeof(object)]) == typeof(object))
                != (Declarer(type.ClrType!, "GetHashCode", []) == typeof(object)))
            .Select(type => type.Name);
        await Assert.That(string.Join(", ", half)).IsEqualTo("");
    }
}
