using EveryType = PLang.Tests.App.EqualEmptyTests.EveryTypeTests;
using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;
using item = global::app.type.item;

namespace PLang.Tests.App.FileInTextTests;

// Asked of every plang type: a text shows what write out shows, and "exists" and "defined" have an answer. The types and a value of
// each are EveryTypeTests' own, so a new type joins one list (it fails EveryType_IsInOneOfTheLists until it does) and
// is then asked here too.
public class EveryTypeInTextAndExistsTests
{
    // those that answer "exists" by what is at their place; every other value that is there exists
    private static readonly string[] ByPlace = ["path", "file", "url", "directory"];

    public static IEnumerable<string> Types() => EveryType.Values;
    public static IEnumerable<string> ThereByValue() => EveryType.Values.Where(type => !ByPlace.Contains(type));

    // ---------- row 1: in a text and through write out, unread and read: the same characters ----------

    private static async Task<string> InAText(EveryType every, Data value, bool read)
    {
        if (read) await value.Value();
        await every.Ctx.Variable.Set("v", value);
        var set = await (await every.Ctx.Action("variable.set(Name=%t%, Value=\"[%v%]\")")).Start(every.Ctx);
        await set.IsSuccess();
        var text = (await (await every.Ctx.Variable.Get("t")).Value())!.ToString()!;
        // a last line's end is the channel's own to add, so it is left out on both sides
        return "[" + text[1..^1].TrimEnd('\n', '\r') + "]";
    }

    private static async Task<string> WrittenOut(EveryType every, Data value, bool read)
    {
        if (read) await value.Value();
        await every.Ctx.Variable.Set("v", value);
        await using var channel = new global::app.channel.type.stream.@this(every.Ctx.Actor!.Channel, "out",
            new System.IO.MemoryStream());
        var written = await channel.Write(await every.Ctx.Variable.Get("v"));
        await written.IsSuccess();
        return "[" + System.Text.Encoding.UTF8.GetString(((System.IO.MemoryStream)channel.Stream).ToArray()).TrimEnd('\n', '\r') + "]";
    }

    [Test]
    [MethodDataSource(nameof(Types))]
    public async Task AText_ShowsWhatWriteOutShows_UnreadAndRead(string type)
    {
        await using var every = new EveryType();

        // each is asked of a value of its own: an unread one must still be unread when it is asked
        var writtenUnread = await WrittenOut(every, await every.Value(type, filled: true), read: false);
        var writtenRead = await WrittenOut(every, await every.Value(type, filled: true), read: true);
        var textUnread = await InAText(every, await every.Value(type, filled: true), read: false);
        var textRead = await InAText(every, await every.Value(type, filled: true), read: true);

        await Assert.That(writtenRead).IsEqualTo(writtenUnread).Because("write out, read and unread");
        await Assert.That(textUnread).IsEqualTo(writtenUnread).Because("unread in a text against write out");
        await Assert.That(textRead).IsEqualTo(writtenUnread).Because("read in a text against write out");
    }

    // ---------- row 7: variable.exists asks the thing, variable.defined whether the variable is set ----------

    // `variable.<asked>` of a variable holding the value
    private static async Task<bool> Asked(EveryType every, string asked, Data value)
    {
        await every.Ctx.Variable.Set("v", value);
        var answer = await (await every.Ctx.Action($"variable.{asked}(Name=%v%)")).Start(every.Ctx);
        await Assert.That(answer.Success).IsTrue().Because(answer.Error?.Message ?? "");
        return (await answer.Value())!.ToString() == "true";
    }

    // with something in it or nothing: it is there
    [Test]
    [MethodDataSource(nameof(ThereByValue))]
    public async Task AValueThatIsThere_Exists(string type)
    {
        await using var every = new EveryType();

        await Assert.That(await Asked(every, "exists", await every.Value(type, filled: false))).IsTrue().Because("nothing in it");
        await Assert.That(await Asked(every, "exists", await every.Value(type, filled: true))).IsTrue().Because("something in it");
    }

    [Test]
    [MethodDataSource(nameof(Types))]
    public async Task AVariableThatHoldsOne_IsDefined(string type)
    {
        await using var every = new EveryType();

        await Assert.That(await Asked(every, "defined", await every.Value(type, filled: false))).IsTrue().Because("nothing in it");
        await Assert.That(await Asked(every, "defined", await every.Value(type, filled: true))).IsTrue().Because("something in it");
    }

    // a path, a file or a folder, naming what is there or what is not
    private static Data At(EveryType every, string type, bool there)
    {
        var root = every.App.filesystem.root.Absolute;
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "there"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(root, "there.txt"), "x");
        var name = (there ? "there" : "gone") + (type == "directory" ? "" : ".txt");

        var path = global::app.type.item.path.@this.Resolve(name, every.Ctx);
        object value = type switch
        {
            "path" => path,
            "file" => new item.file.@this(path, every.Ctx),
            _ => new item.directory.@this(path, every.App.type.list["directory"]),
        };
        return new Data("x", value, context: every.Ctx);
    }

    [Test]
    [Arguments("path")]
    [Arguments("file")]
    [Arguments("directory")]
    public async Task APlaceOnDisk_ExistsWhenSomethingIsThere(string type)
    {
        await using var every = new EveryType();

        await Assert.That(await Asked(every, "exists", At(every, type, there: true))).IsTrue();
        await Assert.That(await Asked(every, "exists", At(every, type, there: false))).IsFalse();
    }

    // the variable is set, whatever is on the disk
    [Test]
    [Arguments("path")]
    [Arguments("file")]
    [Arguments("directory")]
    public async Task APlaceThatIsNotThere_IsStillDefined(string type)
    {
        await using var every = new EveryType();

        await Assert.That(await Asked(every, "defined", At(every, type, there: false))).IsTrue();
    }

    [Test]
    [Arguments(200, true)]
    [Arguments(404, false)]
    public async Task AUrl_ExistsWhenTheServerSaysSo_AndIsDefinedEitherWay(int status, bool exists)
    {
        await using var every = new EveryType();
        using var server = new HttpTestServer();
        var address = server.MapStoredBody([1], "text/plain");
        if (status != 200) server.MapStatus(new System.Uri(address).AbsolutePath, status);
        var path = global::app.type.item.path.@this.Resolve(address, every.Ctx);
        await every.App.Give(path);
        Data Url() => new("x", new item.url.@this(path, every.Ctx), context: every.Ctx);

        await Assert.That(await Asked(every, "exists", Url())).IsEqualTo(exists);
        await Assert.That(await Asked(every, "defined", Url())).IsTrue();
    }
}
