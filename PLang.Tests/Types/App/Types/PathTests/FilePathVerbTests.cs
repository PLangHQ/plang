using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using FilePath = global::app.type.item.path.file.@this;
using StatInfo = global::app.type.item.path.@this.StatInfo;

namespace PLang.Tests.App.Types.PathTests;

/// <summary>
/// FilePath verb round-trips. In-root paths auto-grant Authorize.
/// </summary>
public class FilePathVerbTests
{
    private static (global::app.@this app, string root) MakeApp()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-fpv-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(root);
        return (global::PLang.Tests.Parent.App(root).Testing(), root);
    }

    private static FilePath At(global::app.@this app, string root, string name) =>
        app.actor.list.User.Context.File(System.IO.Path.Combine(root, name));

    [Test] public async Task WriteText_ThenReadText_RoundTrips()
    {
        var (app, root) = MakeApp();
        var p = At(app, root, "rt.txt");
        var w = await p.WriteText("round-trip", app.actor.list.User.Context);
        await w.IsSuccess();
        var r = await p.Touch(app.actor.list.User.Context);
        await r.IsSuccess();
        await Assert.That((await r.Value())?.ToString()).IsEqualTo("round-trip");
    }

    [Test] public async Task WriteBytes_ThenReadBytes_RoundTrips()
    {
        var (app, root) = MakeApp();
        var p = At(app, root, "rt.bin");
        var bytes = new byte[] { 1, 2, 3, 9, 8, 7 };
        await p.WriteBytes(bytes, true, app.actor.list.User.Context);
        var r = await p.Bytes(app.actor.list.User.Context);
        await r.IsSuccess();
        await Assert.That(((global::app.type.item.binary.@this)(await r.Value())!).Value).IsEquivalentTo(bytes);
    }

    [Test] public async Task Exists_FalseBeforeWrite_TrueAfterWrite()
    {
        var (app, root) = MakeApp();
        var p = At(app, root, "ex.txt");
        var before = await p.Exists(app.actor.list.User.Context);
        await before.IsSuccess();
        await Assert.That((await before.Value())).IsEqualTo(false);
        await p.WriteText("now exists", app.actor.list.User.Context);
        var after = await p.Exists(app.actor.list.User.Context);
        await Assert.That((await after.Value())).IsEqualTo(true);
    }

    [Test] public async Task AsBooleanAsync_FalseBeforeWrite_TrueAfterWrite()
    {
        // path truthiness is "does it exist" — the dispatch target for
        // `if %path% exists`.
        var (app, root) = MakeApp();
        var p = At(app, root, "asbool.txt");
        await Assert.That(await p.AsBooleanAsync(app.actor.list.User.Context)).IsFalse();
        await p.WriteText("now exists", app.actor.list.User.Context);
        await Assert.That(await p.AsBooleanAsync(app.actor.list.User.Context)).IsTrue();
    }

    [Test] public async Task Delete_RemovesFile_ExistsBecomesFalse()
    {
        var (app, root) = MakeApp();
        var p = At(app, root, "del.txt");
        await p.WriteText("to delete", app.actor.list.User.Context);
        var d = await p.Delete(app.actor.list.User.Context);
        await d.IsSuccess();
        var ex = await p.Exists(app.actor.list.User.Context);
        await Assert.That((await ex.Value())).IsEqualTo(false);
    }

    [Test] public async Task Append_AddsToExistingContent()
    {
        var (app, root) = MakeApp();
        var p = At(app, root, "ap.txt");
        await p.WriteText("abc", app.actor.list.User.Context);
        var context = app.actor.list.User.Context;
        await p.Append(new(context) { Value = context.Ok("def") }, context);
        var r = await p.Touch(app.actor.list.User.Context);
        await Assert.That((await r.Value())?.ToString()).IsEqualTo("abcdef");
    }

    [Test] public async Task Stat_ReportsLength_MatchingWrittenBytes()
    {
        var (app, root) = MakeApp();
        var p = At(app, root, "st.txt");
        await p.WriteText("12345", app.actor.list.User.Context);
        var s = await p.Stat(app.actor.list.User.Context);
        await s.IsSuccess();
        var info = (StatInfo)(await s.Value())!;
        await Assert.That(info.Exists).IsTrue();
        await Assert.That(info.IsFile).IsEqualTo(true);
        await Assert.That(info.Size!.Value).IsEqualTo(5L);
    }

    [Test] public async Task Stat_NonexistentPath_ReportsExistsFalse_StillSuccess()
    {
        var (app, root) = MakeApp();
        var p = At(app, root, "nope.txt");
        var s = await p.Stat(app.actor.list.User.Context);
        await s.IsSuccess();
        var info = (StatInfo)(await s.Value())!;
        await Assert.That(info.Exists).IsFalse();
    }

    [Test] public async Task List_ReturnsDirectoryEntries()
    {
        var (app, root) = MakeApp();
        await At(app, root, "a.txt").WriteText("a", app.actor.list.User.Context);
        await At(app, root, "b.txt").WriteText("b", app.actor.list.User.Context);
        var dir = app.actor.list.User.Context.File(root);
        var list = await dir.List(app.actor.list.User.Context);
        await list.IsSuccess();
        var entries = (await list.Value())!;
        await Assert.That(entries.Count).IsGreaterThanOrEqualTo(2);
    }

    [Test] public async Task WriteText_CreatesMissingParentDirectory()
    {
        var (app, root) = MakeApp();
        var p = app.actor.list.User.Context.File(System.IO.Path.Combine(root, "newsub", "deep", "f.txt"));
        var w = await p.WriteText("nested", app.actor.list.User.Context);
        await w.IsSuccess();
        var r = await p.Touch(app.actor.list.User.Context);
        await Assert.That((await r.Value())?.ToString()).IsEqualTo("nested");
    }

    [Test] public async Task ReadText_NonexistentFile_ReturnsFail_DoesNotThrow()
    {
        var (app, root) = MakeApp();
        var p = At(app, root, "ghost.txt");
        var r = await p.Touch(app.actor.list.User.Context);
        await r.IsFailure();
    }
}
