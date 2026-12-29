using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.file;

/// <summary>A file and a folder inside a text, and what "exists" asks: the edges, in formal steps.</summary>
public class FileInTextTests : NeverSetFixture
{
    private string On(string name) => System.IO.Path.Combine(Dir, name);

    private void OnDisk(string name, string content)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(On(name))!);
        System.IO.File.WriteAllText(On(name), content);
    }

    private async Task Done(params string[] steps)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // ---------- row 2: a file that can't be read, in a text ----------

    [Test]
    public async Task AGoneFile_InAText_IsItsOwnError_AndTheVariableIsNotLeftFailed()
    {
        OnDisk("gone.txt", "x");

        var result = await Run("file.read(Path=\"gone.txt\"); variable.set(Name=%c%, Value=%!data%)",
            "file.delete(Path=\"gone.txt\")", "variable.set(Name=%t%, Value=\"got: %c%\")");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("NotFound").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("gone.txt");
        await Assert.That(await IsSet("t")).IsFalse();
        await Assert.That((await Ctx.Variable.Get("c")).Success).IsTrue().Because("the failure is the step's, not the variable's");
    }

    // a file outside the app's folder that nobody gave the app: the text stops with what reading it answers
    [Test]
    public async Task AFileWithNoPermission_InAText_IsItsOwnError()
    {
        await Rooted();
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N")[..8] + ".txt");
        System.IO.File.WriteAllText(outside, "NOT-YOURS");
        try
        {
            var path = global::app.type.item.path.@this.Resolve("/" + outside, Ctx);
            await Ctx.Variable.Set("c", new global::app.type.item.file.@this(path, Ctx));

            var result = await Run("variable.set(Name=%t%, Value=\"got: %c%\")");

            await Assert.That(result.Success).IsFalse().Because(Why(result));
            await Assert.That(result.Error!.Key).IsEqualTo("PermissionDenied").Because(result.Error.Message);
            await Assert.That(await IsSet("t")).IsFalse();
            await Assert.That((await Ctx.Variable.Get("c")).Success).IsTrue();
        }
        finally { System.IO.File.Delete(outside); }
    }

    // ---------- row 1, an image that was read: in a text what write out shows, and its path by !path ----------

    [Test]
    public async Task AnImageReadAndPutInAText_IsItsBytes_AndItsPathIsStillAsked()
    {
        System.IO.File.WriteAllBytes(On("p.png"), [137, 80, 78, 71, 13, 10, 26, 10]);

        await Done("file.read(Path=\"p.png\"); variable.set(Name=%photo%, Value=%!data%)",
            "variable.set(Name=%t%, Value=\"src: %photo%\")", "variable.set(Name=%p%, Value=\"%photo!path%\")");

        await Assert.That(await Held("t")).IsEqualTo("src: [8 bytes]");
        await Assert.That(await Held("p")).IsEqualTo("/p.png");
    }

    // ---------- row 3: twice in one text, read once (a url: its reads can be counted) ----------

    [Test]
    public async Task TheSameFileTwice_InOneText_IsReadOnce()
    {
        using var server = new HttpTestServer();
        var address = server.MapStoredBody(System.Text.Encoding.UTF8.GetBytes("body"), "text/plain");
        await App.Give(global::app.type.item.path.@this.Resolve(address, Ctx));

        await Done($"file.read(Path=\"{address}\"); variable.set(Name=%c%, Value=%!data%)",
            "variable.set(Name=%t%, Value=\"%c% and %c%\")");

        await Assert.That(await Held("t")).IsEqualTo("body and body");
        await Assert.That(server.Requests.Count(request => request.Method == "GET")).IsEqualTo(1);
    }

    // ---------- row 4: a file read with its variables filled in ----------

    [Test]
    public async Task AFileFilledIn_InAText_IsFilledInOnce()
    {
        OnDisk("mail.txt", "Hi %name%");
        // the value holds what looks like a variable: it is put in as it is, never filled again
        await Ctx.Variable.Set("name", "%other%");
        await Ctx.Variable.Set("other", "FILLED-TWICE");

        await Done("file.read(Path=\"mail.txt\", Template=\"plang\"); variable.set(Name=%c%, Value=%!data%)",
            "variable.set(Name=%t%, Value=\"got: %c%\")");

        await Assert.That(await Held("t")).IsEqualTo("got: Hi %other%");
    }

    // ---------- row 6: a folder written out is its path, and nothing is listed ----------

    [Test]
    public async Task AFolderWithASecretName_WrittenOut_IsItsPath()
    {
        OnDisk("box/SECRET-PLAN.txt", "x");
        Listen();

        await Done("file.read(Path=\"box\"); variable.set(Name=%dir%, Value=%!data%)", "output.write(Data=%dir%)");

        await Assert.That(Output.Trim()).IsEqualTo("/box");
    }

    // nothing is asked of the folder, so one the app may not look into is written all the same
    [Test]
    public async Task ARefusedFolder_WrittenOut_IsItsPath_AndNothingIsAsked()
    {
        await Rooted();
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outdir-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(outside);
        System.IO.File.WriteAllText(System.IO.Path.Combine(outside, "SECRET-PLAN.txt"), "x");
        try
        {
            var path = global::app.type.item.path.@this.Resolve("/" + outside, Ctx);
            await Ctx.Variable.Set("dir", new global::app.type.item.directory.@this(path, App.type.list["directory"]));
            Listen();

            var result = await Run("output.write(Data=%dir%)");

            await Assert.That(result.Success).IsTrue().Because(Why(result));
            await Assert.That(Output).Contains(System.IO.Path.GetFileName(outside));
            await Assert.That(Output).DoesNotContain("SECRET-PLAN");
        }
        finally { System.IO.Directory.Delete(outside, true); }
    }

    // ---------- row 9: asking whether it exists reads nothing ----------

    [Test]
    public async Task AFileAskedExists_IsNotRead()
    {
        OnDisk("here.txt", "x");

        await Done("file.read(Path=\"here.txt\"); variable.set(Name=%c%, Value=%!data%)",
            "variable.exists(Name=%c%); variable.set(Name=%seen%, Value=%!data%)");

        await Assert.That(await Held("seen")).IsEqualTo("true");
        await Assert.That(((global::app.type.item.file.@this)(await Ctx.Variable.Get("c")).Peek()).IsLoaded).IsFalse();
    }

    [Test]
    public async Task AUrlAskedExists_IsNotFetched()
    {
        using var server = new HttpTestServer();
        var address = server.MapStoredBody([1], "text/plain");
        await App.Give(global::app.type.item.path.@this.Resolve(address, Ctx));

        await Done($"file.read(Path=\"{address}\"); variable.set(Name=%c%, Value=%!data%)",
            "variable.exists(Name=%c%); variable.set(Name=%seen%, Value=%!data%)");

        await Assert.That(await Held("seen")).IsEqualTo("true");
        await Assert.That(server.Requests.Where(request => request.Method == "GET")).IsEmpty();
    }

    // ---------- row 10: a path that's refused: the check couldn't be made, which is not a no ----------

    [Test]
    public async Task ARefusedPath_AskedExists_IsTheRefusal()
    {
        await Rooted();
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-asked-" + System.Guid.NewGuid().ToString("N")[..8] + ".txt");
        System.IO.File.WriteAllText(outside, "x");
        try
        {
            await Ctx.Variable.Set("p", global::app.type.item.path.@this.Resolve("/" + outside, Ctx));

            var result = await Run("variable.exists(Name=%p%); variable.set(Name=%seen%, Value=%!data%)");

            await Assert.That(result.Success).IsFalse().Because(Why(result));
            await Assert.That(result.Error!.Key).IsEqualTo("PermissionDenied").Because(result.Error.Message);
            await Assert.That(await IsSet("seen")).IsFalse();
        }
        finally { System.IO.File.Delete(outside); }
    }

    // ---------- row 11: a folder is taken where a path is ----------

    private const string ReadBox = "file.read(Path=\"box\"); variable.set(Name=%dir%, Value=%!data%)";
    private const string LookedInside =
        "condition.if(Left=%dir%, Operator=\"contains\", Right=\"a.txt\") { variable.set(Name=%looked%, Value=true) }";

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFolder_ListedByAnOptionThatTakesAPath(bool lookedFirst)
    {
        OnDisk("box/a.txt", "x");

        await Done([ReadBox, .. lookedFirst ? [LookedInside] : System.Array.Empty<string>(),
            "file.list(Path=%dir%); variable.set(Name=%files%, Value=%!data%)", "variable.set(Name=%t%, Value=\"%files%\")"]);

        await Assert.That(await Held("t")).Contains("/box/a.txt");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFolder_DeletedByAnOptionThatTakesAPath(bool lookedFirst)
    {
        OnDisk("box/a.txt", "x");

        await Done([ReadBox, .. lookedFirst ? [LookedInside] : System.Array.Empty<string>(),
            "file.delete(Path=%dir%, Recursive=true)"]);

        await Assert.That(System.IO.Directory.Exists(On("box"))).IsFalse();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFolder_CopiedByAnOptionThatTakesAPath(bool lookedFirst)
    {
        OnDisk("box/a.txt", "x");

        await Done([ReadBox, .. lookedFirst ? [LookedInside] : System.Array.Empty<string>(),
            "file.copy(Source=%dir%, Destination=\"c\")"]);

        await Assert.That(System.IO.File.Exists(On("c/a.txt"))).IsTrue();
    }

    [Test]
    public async Task AFolder_SavedToAPlangFile_ReadsBackAsTheFolder()
    {
        OnDisk("box/a.txt", "x");

        await Done(ReadBox, LookedInside, "file.save(Path=\"folder.plang\", Value=%dir%)",
            "file.read(Path=\"folder.plang\"); variable.set(Name=%back%, Value=%!data%)",
            "variable.set(Name=%t%, Value=\"at: %back%\")",
            "file.list(Path=%back%); variable.set(Name=%files%, Value=%!data%)", "variable.set(Name=%f%, Value=\"%files%\")");

        await Assert.That((await Ctx.Variable.Get("back")).Peek()).IsTypeOf<global::app.type.item.directory.@this>();
        await Assert.That(await Held("t")).IsEqualTo("at: /box");
        await Assert.That(await Held("f")).Contains("/box/a.txt");
    }

    [Test]
    public async Task AFolderThatIsGone_IsNoInAnIf()
    {
        OnDisk("box/a.txt", "x");
        await Done(ReadBox);
        System.IO.Directory.Delete(On("box"), true);

        await Done("variable.set(Name=%seen%, Value=\"no\")",
            "condition.if(Left=%dir%) { variable.set(Name=%seen%, Value=\"yes\") }");

        await Assert.That(await Held("seen")).IsEqualTo("no");
    }

    // ---------- row 12: %photo!path% ----------

    [Test]
    public async Task AnImagesPath_IsItsPath_BeforeAndAfterItIsUsed()
    {
        System.IO.File.WriteAllBytes(On("p.png"), [137, 80, 78, 71, 13, 10, 26, 10]);
        Listen();

        await Done("file.read(Path=\"p.png\"); variable.set(Name=%photo%, Value=%!data%)",
            "variable.set(Name=%before%, Value=\"%photo!path%\")", "output.write(Data=%photo%)",
            "variable.set(Name=%after%, Value=\"%photo!path%\")");

        await Assert.That(await Held("before")).IsEqualTo("/p.png");
        await Assert.That(await Held("after")).IsEqualTo("/p.png");
    }
}
