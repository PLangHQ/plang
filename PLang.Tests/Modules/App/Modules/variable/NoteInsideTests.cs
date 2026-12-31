namespace PLang.Tests.App.Modules.variable;

/// <summary><c>set %x[0]!note%</c> where nothing can keep it: the step stops and says so, and what it was asked of is as it
/// was.</summary>
public class NoteInsideTests
{
    private global::app.@this _app = null!;
    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    [Before(Test)]
    public void Setup() => _app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-note-" + System.Guid.NewGuid().ToString("N")[..8])).Testing();

    [After(Test)]
    public async Task Cleanup() => await _app.DisposeAsync();

    private async Task<global::app.data.@this> Run(string formal) => await (await Ctx.Action(formal)).Start(Ctx);

    private async Task Refused(string path)
    {
        var written = await Run($"variable.set(Name=%{path}!note%, Value=\"mine\")");

        await Assert.That(written.Error?.Key).IsEqualTo("VariableNotWritable").Because(written.Error?.Message ?? "it was written");
        await Assert.That(written.Error!.Message).Contains("nowhere to keep");
    }

    private async Task Table() => await Ctx.Variable.Set("order", global::PLang.Tests.Shared.Make.FromRaw("name,age\nAda,36\n",
        Ctx.App.type.list[new global::app.type.@this("table", "csv"), Ctx], Ctx, "order"));

    [Test]
    public async Task OnATablesRow_IsRefused()
    {
        await Table();

        await Refused("order[0]");

        await Assert.That((await (await new global::app.type.item.variable.@this("order[0].name", Ctx.App.type.list).Start(Ctx)).Value()).ToString()).IsEqualTo("Ada");
    }

    [Test]
    public async Task OnATablesCell_IsThere()
    {
        await Table();

        await (await Run("variable.set(Name=%order[0].name!note%, Value=\"mine\")")).IsSuccess();

        var note = await new global::app.type.item.variable.@this("order[0].name!note", Ctx.App.type.list).Start(Ctx);
        await Assert.That((await note.Value()).ToString()).IsEqualTo("mine");
    }

    // shared by every app made from this one: nothing is written into it
    [Test]
    [Arguments("!app.type.list[0]")]
    [Arguments("types[0]")]
    public async Task OnARowOfAProgramsStructure_IsRefused(string path)
    {
        await (await Run("variable.set(Name=%types%, Value=%!app.type.list%)")).IsSuccess();
        var before = _app.type.list.Items().First();

        await Refused(path);

        await Assert.That(ReferenceEquals(_app.type.list.Items().First(), before)).IsTrue();
        await Assert.That(_app.type.list.At(0, Ctx)!.HasProperties).IsFalse();
    }
}
