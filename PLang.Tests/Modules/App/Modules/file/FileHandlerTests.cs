using app.actor.context;
using app;
using app.type.item.variable;
using app.module.file;
using PLangPath = global::app.type.item.path.@this;
using PLangFilePath = global::app.type.item.path.file.@this;

namespace PLang.Tests.App.actions.file;

public class FileHandlerTests : IDisposable
{
    private readonly string _tempDir;
    private readonly global::app.@this _app;

    public FileHandlerTests()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Root.App(_tempDir).Testing();
    }

    public void Dispose()
    {
        _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        if (System.IO.Directory.Exists(_tempDir))
            System.IO.Directory.Delete(_tempDir, true);
    }

    private string TempPath(string relativePath) =>
        System.IO.Path.Combine(_tempDir, relativePath);

    private global::app.data.@this<PLangPath> MakePath(string relativePath) =>
        new("", _app.actor.list.User.Context.File(TempPath(relativePath)), context: _app.actor.list.User.Context);

    private global::app.data.@this<PLangPath> MakeAbsPath(string absolutePath) =>
        new("", _app.actor.list.User.Context.File(absolutePath), context: _app.actor.list.User.Context);

    // --- Save ---

    [Test]
    public async Task Save_ReturnsFileWithCorrectPaths()
    {
        var action = new Save(_app.actor.list.User.Context) { Path = MakePath("test.txt"), Value = _app.actor.list.User.Context.Ok("hello") };
        await action.Attach(null, _app.actor.list.User.Context);
        var result = await action.Start();

        await result.IsSuccess();
        var f = (await result.Value()) as PLangPath;
        await Assert.That(f).IsNotNull();
        await Assert.That(f!.Absolute).IsEqualTo(TempPath("test.txt"));
        await Assert.That(f.Relative(_app.actor.list.User.Context).Raw).IsEqualTo("/test.txt");
    }

    [Test]
    public async Task Save_FileExists_AfterSave()
    {
        var action = new Save(_app.actor.list.User.Context) { Path = MakePath("exists.txt"), Value = _app.actor.list.User.Context.Ok("data") };
        await action.Attach(null, _app.actor.list.User.Context);
        await action.Start();

        await Assert.That(System.IO.File.Exists(TempPath("exists.txt"))).IsTrue();
    }

    // --- Read ---

    [Test]
    public async Task Read_ReturnsFileObject()
    {
        System.IO.File.WriteAllText(TempPath("read.txt"), "content here");

        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("read.txt") };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("content here");
    }

    [Test]
    public async Task Read_AsText_LandsTheContentAsText_NotAFileReference()
    {
        // `read notes.md as text` — the declared type beats the extension kind ({file, md}): the content is
        // born as text (its characters) through the type's own birth from the bytes, so the landed value IS a
        // text, not a file reference (%r!type.name% is text). The builder routes `as text` to this Type slot.
        System.IO.File.WriteAllText(TempPath("notes.md"), "# hello");
        var ctx = _app.actor.list.User.Context;
        var asText = new global::app.data.@this("type", _app.type.list["text"], context: ctx).As<global::app.type.@this>();
        var action = new Read(ctx) { Path = MakePath("notes.md"), Type = asText };
        var result = await action.Start();

        await result.IsSuccess();
        // Assert BEFORE materializing. Without the Type branch the read lands a {file, md} reference whose
        // Value() would still decode to "# hello" — hiding the missing branch. The declared type and the
        // unread value's text face distinguish them: the as-type declares text and reads the characters now;
        // a reference declares file and its Peek is the location, not the content.
        await Assert.That(result.Type!.Name).IsEqualTo("text");
        await Assert.That(result.Peek()?.ToString()).IsEqualTo("# hello");
    }

    [Test]
    public async Task Read_AsText_Build_PublishesTheAsType_SoTheCaptureTakesText()
    {
        // Build simulates what the read lands, so the `write to %r%` capture takes its type. With `as text`,
        // Build must publish `text` — not the path's {file, md} reference type, which the capture would then
        // declare and fail to make from the text the run lands ("cannot make a 'file' from a text value").
        System.IO.File.WriteAllText(TempPath("notes.md"), "# hello");
        var ctx = _app.actor.list.User.Context;
        var asText = new global::app.data.@this("type", _app.type.list["text"], context: ctx).As<global::app.type.@this>();
        var build = await new Read(ctx) { Path = MakePath("notes.md"), Type = asText }.Build();

        await build.IsSuccess();
        var captured = (await build.Value()) as global::app.type.@this;
        await Assert.That(captured).IsNotNull();
        await Assert.That(captured!.Name).IsEqualTo("text");
    }

    [Test]
    public async Task Read_AsText_VariablePath_Build_PublishesText()
    {
        // The step names its type at build whatever the path holds: `read %file% as text, write to %r%` must
        // publish text even though the path is a variable (known only at run). Red before the reorder — Build
        // returned Context.Ok() on a variable path before the Type was asked, so the capture took nothing.
        var ctx = _app.actor.list.User.Context;
        var asText = new global::app.data.@this("type", _app.type.list["text"], context: ctx).As<global::app.type.@this>();
        var varPath = new global::app.data.@this("Path",
            new global::app.type.item.text.@this("%somefile%", _app.type.list[new global::app.type.@this("text", template: new global::app.type.item.template.kind.plang.@this()), ctx]),
            context: ctx).As<global::app.type.item.path.@this>();
        await Assert.That(varPath.HasVariable).IsTrue();
        var build = await new Read(ctx) { Path = varPath, Type = asText }.Build();

        await build.IsSuccess();
        var captured = (await build.Value()) as global::app.type.@this;
        await Assert.That(captured).IsNotNull();
        await Assert.That(captured!.Name).IsEqualTo("text");
    }

    [Test]
    public async Task Read_ExtensionRegisteredAtRuntime_FileKindIsTheRegisteredKind()
    {
        // `.abcdata` is unknown until a format `abc` takes that extension; from then on the
        // extension answers to the registered kind, `abc`.
        System.IO.File.WriteAllText(TempPath("before.abcdata"), "x");
        var before = await new Read(_app.actor.list.User.Context) { Path = MakePath("before.abcdata") }.Start();

        _app.type.list.Add([new global::app.type.kind.@this(
            new global::app.Attributes.FormatAttribute("abc", "application/abcdata", ".abc", ".abcdata"), _app.type.list.Own("binary"))]);
        System.IO.File.WriteAllText(TempPath("after.abcdata"), "x");
        var after = await new Read(_app.actor.list.User.Context) { Path = MakePath("after.abcdata") }.Start();

        await after.IsSuccess();
        await Assert.That(after.Type.Name).IsEqualTo("file");
        await Assert.That(after.Type.kind.Name).IsEqualTo("abc");
        // Named at creation: a file made before the registration keeps its earlier answer.
        await Assert.That(before.Type.kind.Name).IsEqualTo("abcdata");
    }

    [Test]
    public async Task Read_JpegExtension_FileKindIsCanonicalJpg()
    {
        System.IO.File.WriteAllBytes(TempPath("photo.jpeg"), new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        var result = await new Read(_app.actor.list.User.Context) { Path = MakePath("photo.jpeg") }.Start();

        await result.IsSuccess();
        await Assert.That(result.Type.kind.Name).IsEqualTo("jpg");
    }

    [Test]
    public async Task Read_UnregisteredSchemePath_SurfacesTypedError_NotNre()
    {
        // An unregistered scheme (s3://) fails path conversion. The pipeline
        // surfaces that typed error through the dispatch's parameter-resolution
        // guard: the read step fails cleanly with SchemeNotRegistered, no NRE.
        var context = _app.actor.list.User.Context;
        var goal = await RealGoalLoad.ViaChannel(_app, Make.Goal(context, "TestUnregisteredScheme",
            Make.Step("read s3 file",
                Make.Action(context, "file", "read", ("path", "s3://bucket/key")))));

        var result = await goal.Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("SchemeNotRegistered");
    }

    [Test]
    public async Task Read_ContentIsLazy()
    {
        System.IO.File.WriteAllText(TempPath("lazy.txt"), "lazy content");

        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("lazy.txt") };
        var result = await action.Start();

        await Assert.That((await result.Value())?.ToString()).IsEqualTo("lazy content");
    }

    [Test]
    public async Task Read_NonexistentFile_ReturnsError()
    {
        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("nonexistent.txt") };
        var result = await action.Start();

        await result.IsFailure();
    }

    // --- Read with Template (Gap 2 from coder handover) ---

    [Test]
    public async Task Read_TemplateTrue_ResolvesVariableInContent()
    {
        System.IO.File.WriteAllText(TempPath("template.txt"), "Hello %name%, welcome");
        await _app.actor.list.User.Context.Variable.Set("name", "Ingi");

        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("template.txt"),
            Template = new global::app.data.@this("Template", "plang", context: _app.actor.list.User.Context).As<global::app.type.item.choice.@this<global::app.type.item.template.kind.@this>>()
        };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello Ingi, welcome");
    }

    [Test]
    public async Task Read_TemplateFalse_LeavesVariableLiteral()
    {
        // Default value of Template is false (per [Default(false)]). Even
        // when %var% is set, the literal must come back unresolved.
        System.IO.File.WriteAllText(TempPath("literal.txt"), "Hello %name%, welcome");
        await _app.actor.list.User.Context.Variable.Set("name", "Ingi");

        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("literal.txt")
        };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello %name%, welcome");
    }

    // The programmer's request is a birth fact: the file comes back unread, its type marked a template.
    [Test]
    public async Task Read_TemplateTrue_IsAFileMarkedATemplate_NothingRead()
    {
        System.IO.File.WriteAllText(TempPath("marked.txt"), "Hello %name%");

        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("marked.txt"),
            Template = new global::app.data.@this("Template", "plang", context: _app.actor.list.User.Context).As<global::app.type.item.choice.@this<global::app.type.item.template.kind.@this>>()
        };
        var result = await action.Start();

        await result.IsSuccess();
        var file = result.Peek() as global::app.type.item.file.@this;
        await Assert.That(file).IsNotNull();
        await Assert.That(file!.IsLoaded).IsFalse();
        await Assert.That(result.Type.Template?.Name).IsEqualTo("plang");
        // what the content holds is known once it is read — nothing is read yet
        await Assert.That(result.HasVariable).IsFalse();
    }

    // The content renders when it is used, against the variables then — lazily.
    [Test]
    public async Task Read_TemplateTrue_RendersAtUse()
    {
        System.IO.File.WriteAllText(TempPath("late.txt"), "Hello %name%");
        await _app.actor.list.User.Context.Variable.Set("name", "before");

        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("late.txt"),
            Template = new global::app.data.@this("Template", "plang", context: _app.actor.list.User.Context).As<global::app.type.item.choice.@this<global::app.type.item.template.kind.@this>>()
        };
        var result = await action.Start();
        await _app.actor.list.User.Context.Variable.Set("name", "after");

        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello after");
    }

    // --- Copy ---

    [Test]
    public async Task Copy_ReturnsFileWithSource()
    {
        System.IO.File.WriteAllText(TempPath("src.txt"), "source data");

        var action = new Copy(_app.actor.list.User.Context) { Source = MakePath("src.txt"), Destination = MakePath("dst.txt") };
        var result = await action.Start();

        await result.IsSuccess();
        var f = (await result.Value()) as PLangPath;
        await Assert.That(f).IsNotNull();
        await Assert.That(f!.Relative(_app.actor.list.User.Context).Raw).IsEqualTo("/dst.txt");
    }

    [Test]
    public async Task Copy_NonexistentSource_ReturnsFileNotFound()
    {
        var action = new Copy(_app.actor.list.User.Context) { Source = MakePath("nope.txt"), Destination = MakePath("dst.txt") };
        var result = await action.Start();

        await result.IsFailure();
    }

    [Test]
    public async Task Copy_Directory_CopiesAllFiles()
    {
        var srcDir = TempPath("copy_dir");
        System.IO.Directory.CreateDirectory(srcDir);
        System.IO.File.WriteAllText(System.IO.Path.Combine(srcDir, "a.txt"), "a");

        var action = new Copy(_app.actor.list.User.Context) { Source = MakeAbsPath(srcDir), Destination = MakePath("copy_dir_dst") };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(TempPath("copy_dir_dst"), "a.txt"))).IsTrue();
    }

    // --- Move ---

    [Test]
    public async Task Move_ReturnsFileWithSource()
    {
        System.IO.File.WriteAllText(TempPath("move_src.txt"), "move data");

        var action = new Move(_app.actor.list.User.Context) { Source = MakePath("move_src.txt"), Destination = MakePath("move_dst.txt") };
        var result = await action.Start();

        await result.IsSuccess();
        var f = (await result.Value()) as PLangPath;
        await Assert.That(f).IsNotNull();
        await Assert.That(f!.Relative(_app.actor.list.User.Context).Raw).IsEqualTo("/move_dst.txt");
    }

    [Test]
    public async Task Move_NonexistentSource_ReturnsFileNotFound()
    {
        var action = new Move(_app.actor.list.User.Context) { Source = MakePath("nope.txt"), Destination = MakePath("dst.txt") };
        var result = await action.Start();

        await result.IsFailure();
    }

    [Test]
    public async Task Move_Directory_MovesDirectory()
    {
        var srcDir = TempPath("move_dir");
        System.IO.Directory.CreateDirectory(srcDir);
        System.IO.File.WriteAllText(System.IO.Path.Combine(srcDir, "a.txt"), "a");

        var action = new Move(_app.actor.list.User.Context) { Source = MakeAbsPath(srcDir), Destination = MakePath("move_dir_dst") };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That(System.IO.Directory.Exists(srcDir)).IsFalse();
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(TempPath("move_dir_dst"), "a.txt"))).IsTrue();
    }

    // --- Delete ---

    [Test]
    public async Task Delete_ReturnsFile()
    {
        System.IO.File.WriteAllText(TempPath("del.txt"), "delete me");

        var action = new Delete(_app.actor.list.User.Context) { Path = MakePath("del.txt") };
        var result = await action.Start();

        await result.IsSuccess();
        var f = (await result.Value()) as PLangPath;
        await Assert.That(f).IsNotNull();
        await Assert.That(await f!.AsBooleanAsync(_app.actor.list.User.Context)).IsFalse();
    }

    [Test]
    public async Task Delete_NonexistentFile_ReturnsError()
    {
        var action = new Delete(_app.actor.list.User.Context) { Path = MakePath("nope.txt") };
        var result = await action.Start();

        await result.IsFailure();
    }

    [Test]
    public async Task Delete_NonexistentFile_IsNotFound()
    {
        // nothing there is NotFound — a step that doesn't mind ignores it on its error: on error 'NotFound' ignore
        var action = new Delete(_app.actor.list.User.Context) { Path = MakePath("nope.txt") };
        var result = await action.Start();

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("NotFound");
    }

    [Test]
    public async Task Delete_Directory_Recursive()
    {
        var dir = TempPath("del_dir");
        System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "child.txt"), "data");

        var action = new Delete(_app.actor.list.User.Context) { Path = MakeAbsPath(dir), Recursive = (global::app.type.item.@bool.@this)true };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That(System.IO.Directory.Exists(dir)).IsFalse();
    }

    // --- Exists ---

    [Test]
    public async Task Exists_ExistingFile_ReturnsTrue()
    {
        System.IO.File.WriteAllText(TempPath("check.txt"), "present");

        var action = new Exists(_app.actor.list.User.Context) { Path = MakePath("check.txt") };
        var result = await action.Start();

        await result.IsSuccess();
        var f = (await result.Value()) as PLangPath;
        await Assert.That(f).IsNotNull();
        await Assert.That(await f!.AsBooleanAsync(_app.actor.list.User.Context)).IsTrue();
    }

    [Test]
    public async Task Exists_NonexistentFile_ReturnsFalse()
    {
        var action = new Exists(_app.actor.list.User.Context) { Path = MakePath("missing.txt") };
        var result = await action.Start();

        await result.IsSuccess();
        var f = (await result.Value()) as PLangPath;
        await Assert.That(f).IsNotNull();
        await Assert.That(await f!.AsBooleanAsync(_app.actor.list.User.Context)).IsFalse();
    }

    // --- List ---

    [Test]
    public async Task List_ReturnsFileArray()
    {
        var subDir = TempPath("listdir");
        System.IO.Directory.CreateDirectory(subDir);
        System.IO.File.WriteAllText(System.IO.Path.Combine(subDir, "a.txt"), "a");
        System.IO.File.WriteAllText(System.IO.Path.Combine(subDir, "b.txt"), "b");

        var action = new List(_app.actor.list.User.Context) { Path = MakeAbsPath(subDir) };
        var result = await action.Start();

        await result.IsSuccess();
        var files = result.GetValue<List<PLangPath>>();
        await Assert.That(files).IsNotNull();
        await Assert.That(files!.Count).IsEqualTo(2);
    }

    [Test]
    public async Task List_WithPattern_FiltersFiles()
    {
        var subDir = TempPath("listpattern");
        System.IO.Directory.CreateDirectory(subDir);
        System.IO.File.WriteAllText(System.IO.Path.Combine(subDir, "a.txt"), "a");
        System.IO.File.WriteAllText(System.IO.Path.Combine(subDir, "b.md"), "b");

        var action = new List(_app.actor.list.User.Context) { Path = MakeAbsPath(subDir), Pattern = (global::app.type.item.text.@this)"*.txt" };
        var result = await action.Start();

        await result.IsSuccess();
        var files = result.GetValue<List<PLangPath>>();
        await Assert.That(files).IsNotNull();
        await Assert.That(files!.Count).IsEqualTo(1);
    }

    [Test]
    public async Task List_Recursive_FindsNestedFiles()
    {
        var subDir = TempPath("listrecursive");
        var nested = System.IO.Path.Combine(subDir, "sub");
        System.IO.Directory.CreateDirectory(subDir);
        System.IO.Directory.CreateDirectory(nested);
        System.IO.File.WriteAllText(System.IO.Path.Combine(subDir, "top.txt"), "top");
        System.IO.File.WriteAllText(System.IO.Path.Combine(nested, "deep.txt"), "deep");

        var action = new List(_app.actor.list.User.Context) { Path = MakeAbsPath(subDir), Recursive = (global::app.type.item.@bool.@this)true };
        var result = await action.Start();

        await result.IsSuccess();
        var files = result.GetValue<List<PLangPath>>();
        await Assert.That(files).IsNotNull();
        await Assert.That(files!.Count).IsEqualTo(2);
    }

    [Test]
    public async Task List_NonexistentDirectory_ReturnsError()
    {
        var action = new List(_app.actor.list.User.Context) { Path = MakePath("nodir") };
        var result = await action.Start();

        await result.IsFailure();
    }

    // --- File type object properties ---

    [Test]
    public async Task FileType_MimeType_FromExtension()
    {
        System.IO.File.WriteAllText(TempPath("doc.md"), "# Hello");

        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("doc.md") };
        var result = await action.Start();

        // Stage 3: a read is a `file` REFERENCE — name is the headline "file",
        // kind is the extension (md); the content family appears on narrow.
        await Assert.That(result.Type!.Name).IsEqualTo("file");
        await Assert.That(result.Type!.kind.Name).IsEqualTo("md");
    }

    [Test]
    public async Task FileType_Size_IsLazy()
    {
        System.IO.File.WriteAllText(TempPath("sized.txt"), "12345");

        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("sized.txt") };
        var result = await action.Start();
        var content = (await result.Value())?.ToString();

        await Assert.That(content!.Length).IsEqualTo(5);
    }

    [Test]
    public async Task FileType_ToString_ReturnsContent()
    {
        System.IO.File.WriteAllText(TempPath("tostring.txt"), "file-content");

        var action = new Read(_app.actor.list.User.Context) { Path = MakePath("tostring.txt") };
        var result = await action.Start();

        await Assert.That((await result.Value())!.ToString()).IsEqualTo("file-content");
    }

    // --- Integration: file.exists -> Variables -> output.write ---

    [Test]
    public async Task Integration_FileExists_FlowsThroughVariables_ToOutput()
    {
        System.IO.File.WriteAllText(TempPath("real.txt"), "I exist");

        var captureStream = new System.IO.MemoryStream();
        _app.actor.list.User.Channel.Register(new StreamChannel(_app.actor.list.User.Channel,
            global::app.channel.list.@this.Output, captureStream,
            ChannelDirection.Output, ownsStream: true)
        { Mime = "text/plain", Framed = true });

        var context = _app.actor.list.User.Context;
        var goal = await RealGoalLoad.ViaChannel(_app, Make.Goal(context, "TestFileExistsFlow",
            Make.Step("check if file exists",
                Make.Action(context, "file", "exists", Make.Param(context, "path", TempPath("real.txt"), "path")),
                Make.Action(context, "variable", "set",
                    Make.Param(context, "Name", "fileResult", "variable"), ("Value", "%!data%"))),
            Make.Step("write exists result",
                Make.Action(context, "output", "write", ("Data", "%fileResult.Exists%")))));

        var goalResult = await goal.Start(context);

        await goalResult.IsSuccess();

        var fileData = await context.Variable.Get("fileResult");
        await Assert.That(fileData).IsNotNull();
        var fileObj = (await fileData!.Value()) as PLangPath;
        await Assert.That(fileObj).IsNotNull();
        await Assert.That(await fileObj!.AsBooleanAsync(_app.actor.list.User.Context)).IsTrue();

        var existsData = await new global::app.type.item.variable.@this("fileResult.Exists", context.App.type.list).Start(context);
        await Assert.That(existsData).IsNotNull();
        await Assert.That((await existsData!.Value())?.ToString()).IsEqualTo("true");

        captureStream.Position = 0;
        var output = new System.IO.StreamReader(captureStream).ReadToEnd();
        await Assert.That(output).IsEqualTo("true\n");
    }

    [Test]
    public async Task Integration_FileNotExists_FlowsThroughVariables_ToOutput()
    {
        var captureStream = new System.IO.MemoryStream();
        _app.actor.list.User.Channel.Register(new StreamChannel(_app.actor.list.User.Channel,
            global::app.channel.list.@this.Output, captureStream,
            ChannelDirection.Output, ownsStream: true)
        { Mime = "text/plain", Framed = true });

        var context = _app.actor.list.User.Context;
        var goal = await RealGoalLoad.ViaChannel(_app, Make.Goal(context, "TestFileNotExistsFlow",
            Make.Step("check if file exists",
                Make.Action(context, "file", "exists", Make.Param(context, "path", TempPath("ghost.txt"), "path")),
                Make.Action(context, "variable", "set",
                    Make.Param(context, "Name", "fileResult", "variable"), ("Value", "%!data%"))),
            Make.Step("write exists result",
                Make.Action(context, "output", "write", ("Data", "%fileResult.Exists%")))));

        var goalResult = await goal.Start(context);

        await goalResult.IsSuccess();

        var existsData = await new global::app.type.item.variable.@this("fileResult.Exists", context.App.type.list).Start(context);
        await Assert.That(existsData).IsNotNull();
        await Assert.That((await existsData!.Value())?.ToString()).IsEqualTo("false");

        captureStream.Position = 0;
        var output = new System.IO.StreamReader(captureStream).ReadToEnd();
        await Assert.That(output).IsEqualTo("false\n");
    }
}
