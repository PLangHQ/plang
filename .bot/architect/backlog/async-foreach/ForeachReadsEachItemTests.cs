namespace PLang.Tests.App.DataTests;

// foreach reads each item when the loop reaches it: a container holding variables is never rendered before the first
// iteration, so a variable the loop sets while handling one item is seen by the next. Content not yet read (raw json, a
// file) is read, because the loop walks its elements.
public class ForeachReadsEachItemTests
{
    [Test] public async Task ATemplateList_EachItemIsReadWhenTheLoopReachesIt()
    {
        await using var app = new global::app.@this("/app", global::PLang.Tests.Parent.Actor).Testing();
        var ctx = app.actor.list.User.Context;
        await ctx.Variable.Set("a", "first");
        await ctx.Variable.Set("b", "before");
        // the list as the build keeps a literal holding variables: a slice of the .pr, marked a template, naming them
        const string slice = "[\"%a%\", \"%b%\"]";
        var type = app.type.list[new global::app.type.@this("list", template: new global::app.type.item.template.kind.plang.@this()), ctx];
        var rows = new global::app.data.@this("rows", new global::app.type.item.wire.template(slice, type, app.type.list.Plang,
            global::app.View.Store, new global::app.type.item.variable.parser.@this(slice, app.type.list).Variable, built: true), context: ctx);

        var seen = new List<string?>();
        foreach (var (_, item) in await rows.EnumerateItems())
        {
            seen.Add((await item.Value())?.ToString());
            // the loop's body, handling the first item, sets %b%
            await ctx.Variable.Set("b", "set by the loop");
        }

        await Assert.That(seen).IsEquivalentTo(new[] { "first", "set by the loop" });
    }

    [Test] public async Task AFileNotYetRead_IsWalkedByItsElements()
    {
        var root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-foreachfile-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        await using var app = new global::app.@this(root, global::PLang.Tests.Parent.Actor).Testing();
        var ctx = app.actor.list.User.Context;
        System.IO.File.WriteAllText(System.IO.Path.Combine(root, "rows.json"), "[1, 2, 3]");
        var read = await ctx.File(System.IO.Path.Combine(root, "rows.json")).Read(ctx);

        var seen = new List<string?>();
        foreach (var (_, item) in await read.EnumerateItems())
            seen.Add((await item.Value())?.ToString());

        await Assert.That(seen).IsEquivalentTo(new[] { "1", "2", "3" });
    }

    [Test] public async Task RawJson_IsWalkedByItsElements()
    {
        await using var app = new global::app.@this("/app", global::PLang.Tests.Parent.Actor).Testing();
        var ctx = app.actor.list.User.Context;
        var rows = new global::app.data.@this("rows", "[{\"a\": 1}, \"two\"]", new global::app.type.@this("item", "json"), context: ctx);

        var seen = new List<string?>();
        foreach (var (_, item) in await rows.EnumerateItems())
            seen.Add((await item.Value())?.Type.Name);

        await Assert.That(seen).IsEquivalentTo(new[] { "dict", "text" });
    }
}
