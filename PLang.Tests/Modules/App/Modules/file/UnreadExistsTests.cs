using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.file;

/// <summary>A value nobody has read, asked whether it is there, answers as what it reads into, and stays unread.</summary>
public class UnreadExistsTests : NeverSetFixture
{
    private const string Kept = "file.read(Path=\"kept.plang\"); variable.set(Name=%k%, Value=%!data%)";
    private const string Ask = "variable.exists(Name=%k.at%); variable.set(Name=%seen%, Value=%!data%)";

    // kept.plang holds {"at": a path to `name`}
    private async Task Keep(string name)
    {
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, "here.txt"), "x");
        await Ctx.Variable.Set("p", global::app.type.item.path.@this.Resolve("/" + name, Ctx));
        await Done("variable.set(Name=%d%, Value={\"at\": %p%})", "file.save(Path=\"kept.plang\", Value=%d%)");
    }

    private async Task Done(params string[] steps)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    [Test]
    [Arguments("here.txt", "true")]
    [Arguments("gone.txt", "false")]
    public async Task APathKeptInAPlangFile_AsksItsPlace_BeforeAndAfterItIsRead(string name, string there)
    {
        await Keep(name);

        await Done(Kept, Ask);
        await Assert.That(await Held("seen")).IsEqualTo(there).Because("unread");

        await Done("variable.set(Name=%t%, Value=\"at: %k.at%\")", "condition.if(Left=%k.at%) { variable.set(Name=%x%, Value=1) }", Ask);
        await Assert.That(await Held("seen")).IsEqualTo(there).Because("read");
        await Assert.That(await Held("t")).IsEqualTo($"at: /{name}");
    }

    // the question changes nothing: what is saved after it is what was saved before
    [Test]
    public async Task AskedExists_TheValueIsSavedAsItWas()
    {
        await Keep("gone.txt");

        await Done(Kept, "file.save(Path=\"before.json\", Value=%k%)", Ask, "file.save(Path=\"after.json\", Value=%k%)");

        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "after.json")))
            .IsEqualTo(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "before.json")));
    }

    // json content is there as it stands: characters that are no json are never read to know
    [Test]
    public async Task JsonContent_IsThere_AndIsNotParsed()
    {
        var kind = App.type.list[new global::app.type.@this("item", "json"), Ctx].kind;
        await Ctx.Variable.Set("k", (await kind.Load("{ no json", Ctx))!.Peek());

        await Done("variable.exists(Name=%k%); variable.set(Name=%seen%, Value=%!data%)");

        await Assert.That((await Ctx.Variable.Get("k")).Peek()).IsTypeOf<global::app.type.item.kind.json.source>();
        await Assert.That(await Held("seen")).IsEqualTo("true");
    }
}
