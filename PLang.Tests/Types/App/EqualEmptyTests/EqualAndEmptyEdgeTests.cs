using Operator = global::app.data.Operator;
using Comparison = global::app.data.Comparison;
using item = global::app.type.item;

namespace PLang.Tests.App.EqualEmptyTests;

// The edges of "is empty" and "equals", asked as a step asks: through the operator.
public class EqualAndEmptyEdgeTests : System.IAsyncDisposable
{
    private readonly string _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-equal-" + System.Guid.NewGuid().ToString("N")[..8]);
    private global::app.@this? _app;

    private global::app.@this App
    {
        get
        {
            if (_app != null) return _app;
            System.IO.Directory.CreateDirectory(_root);
            return _app = global::PLang.Tests.Root.App(_root).Testing();
        }
    }

    private global::app.actor.context.@this Ctx => App.actor.list.User.Context;

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        if (_app != null) await _app.DisposeAsync();
        if (System.IO.Directory.Exists(_root)) System.IO.Directory.Delete(_root, true);
    }

    private Data Held(object? value) => new("x", value, context: Ctx);

    private global::app.type.item.path.@this Path(string raw) => global::app.type.item.path.@this.Resolve(raw, Ctx);

    // row 10
    [Test]
    public async Task AFileThatCannotBeRead_AskedIsEmpty_AnswersItsOwnError()
    {
        _ = App;
        var full = System.IO.Path.Combine(_root, "gone.txt");
        System.IO.File.WriteAllText(full, "a");
        var file = Held(new item.file.@this(Path("gone.txt"), Ctx));
        System.IO.File.Delete(full);
        var unread = await new item.file.@this(Path("gone.txt"), Ctx).Content(Ctx);
        await Assert.That(unread.Success).IsFalse();

        var answer = await new Operator("isempty").Evaluate(file, null, Ctx);

        await Assert.That(answer.Success).IsFalse();
        await Assert.That(answer.Error!.Key).IsEqualTo(unread.Error!.Key);
    }

    // an image that can't be read, compared: its own error both ways round, never "not equal"
    [Test]
    public async Task AnImageThatCannotBeRead_ComparedInAStep_AnswersItsOwnError()
    {
        _ = App;
        var type = App.type.list["image"];
        var other = new item.image.@this([137, 80, 78, 71, 13, 10, 26, 10], type);
        Data Gone() => Held(new item.image.@this(Path("gone.png"), type));
        var read = await Path("gone.png").Bytes(Ctx);
        await Assert.That(read.Success).IsFalse();

        foreach (var (left, right) in new[] { (Gone(), Held(other)), (Held(other), Gone()) })
        {
            var answer = await new Operator("==").Evaluate(left, right, Ctx);

            await Assert.That(answer.Success).IsFalse();
            await Assert.That(answer.Error!.Key).IsEqualTo(read.Error!.Key);
        }
    }

    // an image not read yet, asked "is empty": read to know
    [Test]
    [Arguments(0, true)]
    [Arguments(8, false)]
    public async Task AnImageNotReadYet_AskedIsEmpty_IsReadToKnow(int bytes, bool empty)
    {
        _ = App;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(_root, "photo.png"), new byte[bytes]);

        await Assert.That(await new item.image.@this(Path("photo.png"), App.type.list["image"]).IsEmpty(Ctx)).IsEqualTo(empty);
    }

    // an image that can't be read, asked "is empty": its own error, never "no"
    [Test]
    public async Task AnImageThatCannotBeRead_AskedIsEmpty_AnswersItsOwnError()
    {
        _ = App;
        var read = await Path("gone.png").Bytes(Ctx);
        await Assert.That(read.Success).IsFalse();
        var image = new item.image.@this(Path("gone.png"), App.type.list["image"]);

        var unread = await Assert.That(async () => await image.IsEmpty(Ctx)).Throws<global::app.error.AppException>();

        await Assert.That(unread!.Error.Key).IsEqualTo(read.Error!.Key);
    }

    // a folder that can't be listed, asked "is empty": its own error, never "no"
    [Test]
    public async Task AFolderThatCannotBeListed_AskedIsEmpty_AnswersItsOwnError()
    {
        _ = App;
        var listed = await Path("gone").List(Ctx);
        await Assert.That(listed.Success).IsFalse();
        var folder = Held(new item.directory.@this(Path("gone"), App.type.list["directory"]));

        var answer = await new Operator("isempty").Evaluate(folder, null, Ctx);

        await Assert.That(answer.Success).IsFalse();
        await Assert.That(answer.Error!.Key).IsEqualTo(listed.Error!.Key);
    }

    // row 11: not equal, and never an error. (Green today: a guard for the path's own compare.)
    [Test]
    [Arguments("orders/new.txt", "orders/old.txt")]
    [Arguments("orders/new.txt", "")]
    [Arguments("orders/new.txt", "no\0place")]
    [Arguments("orders/new.txt", "nothing://here")]
    [Arguments("http://example.com/Orders", "http://example.com/orders")]
    public async Task APath_AgainstATextThatIsNotItsPlace_IsNotEqualAndNoError(string place, string text)
    {
        var path = Held(Path(place));
        var equal = new Operator("==");

        var answer = await equal.Evaluate(path, Held(text), Ctx);
        var turned = await equal.Evaluate(Held(text), path, Ctx);

        await Assert.That(answer.Success).IsTrue().Because(answer.Error?.Message ?? "");
        await Assert.That(answer.ToBoolean()).IsFalse();
        await Assert.That(turned.Success).IsTrue().Because(turned.Error?.Message ?? "");
        await Assert.That(turned.ToBoolean()).IsFalse();
    }

    // row 12: a step opens the one not read and compares the bytes; .NET can't wait, so there it equals only itself.
    [Test]
    public async Task AnImageNotReadYet_EqualsInAStep_ButNotToDotNet()
    {
        _ = App;
        byte[] bytes = [137, 80, 78, 71, 13, 10, 26, 10];
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(_root, "photo.png"), bytes);
        var type = App.type.list["image"];
        var read = new item.image.@this(bytes, type);
        var unread = new item.image.@this(Path("photo.png"), type);

        await Assert.That(read.Equals(unread)).IsFalse();
        await Assert.That(unread.Equals(read)).IsFalse();
        await Assert.That(unread.Equals(unread)).IsTrue();

        var answer = await new Operator("==").Evaluate(Held(unread), Held(read), Ctx);

        await Assert.That(answer.Success).IsTrue().Because(answer.Error?.Message ?? "");
        await Assert.That(answer.ToBoolean()).IsTrue();
    }
}
