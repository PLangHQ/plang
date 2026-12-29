using EveryType = PLang.Tests.App.EqualEmptyTests.EveryTypeTests;
using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;
using Operator = global::app.data.Operator;
using item = global::app.type.item;

namespace PLang.Tests.App.FileInTextTests;

// Asked of every plang type: a text shows what write out shows, and "exists" has an answer. The types and a value of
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

    // ---------- row 7: exists ----------

    private static async Task<bool> Exists(EveryType every, Data value)
    {
        var answer = await new Operator("exists").Evaluate(value, null, every.Ctx);
        await Assert.That(answer.Success).IsTrue().Because(answer.Error?.Message ?? "");
        return answer.ToBoolean();
    }

    // with something in it or nothing: it is there
    [Test]
    [MethodDataSource(nameof(ThereByValue))]
    public async Task AValueThatIsThere_Exists(string type)
    {
        await using var every = new EveryType();

        await Assert.That(await Exists(every, await every.Value(type, filled: false))).IsTrue().Because("nothing in it");
        await Assert.That(await Exists(every, await every.Value(type, filled: true))).IsTrue().Because("something in it");
    }

    [Test]
    [Arguments("path")]
    [Arguments("file")]
    [Arguments("directory")]
    public async Task APlaceOnDisk_ExistsWhenSomethingIsThere(string type)
    {
        await using var every = new EveryType();
        var root = every.App.filesystem.root.Absolute;
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "there"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(root, "there.txt"), "x");

        Data At(string name)
        {
            var path = global::app.type.item.path.@this.Resolve(name, every.Ctx);
            object value = type switch
            {
                "path" => path,
                "file" => new item.file.@this(path, every.Ctx),
                _ => new item.directory.@this(path, every.App.type.list["directory"]),
            };
            return new Data("x", value, context: every.Ctx);
        }

        var (there, gone) = type == "directory" ? ("there", "gone") : ("there.txt", "gone.txt");

        await Assert.That(await Exists(every, At(there))).IsTrue();
        await Assert.That(await Exists(every, At(gone))).IsFalse();
    }

    [Test]
    [Arguments(200, true)]
    [Arguments(404, false)]
    public async Task AUrl_ExistsWhenTheServerSaysSo(int status, bool exists)
    {
        await using var every = new EveryType();
        using var server = new HttpTestServer();
        var address = server.MapStoredBody([1], "text/plain");
        if (status != 200) server.MapStatus(new System.Uri(address).AbsolutePath, status);
        var path = global::app.type.item.path.@this.Resolve(address, every.Ctx);
        await every.App.Give(path);

        await Assert.That(await Exists(every, new Data("x", new item.url.@this(path, every.Ctx), context: every.Ctx)))
            .IsEqualTo(exists);
    }
}
