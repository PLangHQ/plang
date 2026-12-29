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

        await Done("file.read(Path=\"here.txt\"); variable.set(Name=%c%, Value=%!data%)", "variable.set(Name=%seen%, Value=\"no\")",
            "condition.if(Left=%c%, Operator=\"exists\") { variable.set(Name=%seen%, Value=\"yes\") }");

        await Assert.That(await Held("seen")).IsEqualTo("yes");
        await Assert.That(((global::app.type.item.file.@this)(await Ctx.Variable.Get("c")).Peek()).IsLoaded).IsFalse();
    }

    [Test]
    public async Task AUrlAskedExists_IsNotFetched()
    {
        using var server = new HttpTestServer();
        var address = server.MapStoredBody([1], "text/plain");
        await App.Give(global::app.type.item.path.@this.Resolve(address, Ctx));

        await Done($"file.read(Path=\"{address}\"); variable.set(Name=%c%, Value=%!data%)",
            "condition.if(Left=%c%, Operator=\"exists\") { variable.set(Name=%seen%, Value=\"yes\") }");

        await Assert.That(await Held("seen")).IsEqualTo("yes");
        await Assert.That(server.Requests.Where(request => request.Method == "GET")).IsEmpty();
    }

    // ---------- row 10: refused by the build ----------

    [Test]
    public async Task Exists_WithARight_IsRefusedByTheBuild()
    {
        var refused = await (await Ctx.Action("condition.if(Left=%x%, Operator=\"exists\", Right=5)")).Build(Ctx);

        await Assert.That(refused).IsNotNull();
        await Assert.That(refused!.list.Select(cause => cause.Key).Append(refused.Key)).Contains("OperandExtra");
    }

    [Test]
    public async Task AnAssertExists_WithNoVariable_IsRefusedByTheBuild()
    {
        var refused = await (await Ctx.Action("assert.compare(Left=\"a.txt\", Operator=\"exists\")")).Build(Ctx);

        await Assert.That(refused).IsNotNull();
        await Assert.That(refused!.list.Select(cause => cause.Key)).Contains("AssertUnvarying");
    }
}
