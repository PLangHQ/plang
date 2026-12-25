namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, the file (rows 46-57).</summary>
public class SchemaFileTests : SchemaFixture
{
    private static string One(string field) => $"{{\"type\":\"object\",\"properties\":{{\"{field}\":{{\"type\":\"string\"}}}}}}";

    private const string Both = "{\"own\": \"a\", \"root\": \"b\", \"up\": \"c\"}";

    /// <summary>The steps of a goal in the folder <c>/sub</c>.</summary>
    private async Task<global::app.data.@this> InSub(params string[] steps)
    {
        var goal = await Goal("Sub", steps);
        var moved = global::PLang.Tests.Shared.Make.Goal(Ctx, "Sub", "/sub/Sub.goal", goal.Step.Items(Ctx)
            .Select(row => (global::app.goal.step.@this)row.Peek())
            .Select(step => new global::PLang.Tests.Shared.Make.StepDef(step.Text, 0, step.Code.Items(Ctx).Select(a => (global::app.goal.step.action.@this)a.Peek()).ToArray()))
            .ToArray());
        var loaded = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(App, moved);
        return await loaded.Start(Ctx);
    }

    [Test] // 46
    [Arguments("x.schema.json", "own")]
    [Arguments("../x.schema.json", "up")]
    [Arguments("/x.schema.json", "root")]
    public async Task S46_TheFile_IsFoundFromTheGoalsFolder(string path, string field)
    {
        File("sub/x.schema.json", One("own"));
        File("x.schema.json", path == "/x.schema.json" ? One("root") : One("up"));

        var result = await InSub($"variable.set(Name=%request%, Value={Both})", $"variable.set(Name=%form%, Value=%request%, Type=\"{path}\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Text($"form.{field}")).IsNotNull();
        await Assert.That(await Text("form.count")).IsEqualTo("1");
    }

    [Test] // 47
    public async Task S47_NoSuchFile_Stops_NamingIt()
    {
        var result = await Run(Make("{}", "nosuch.schema.json"));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("nosuch.schema.json");
        await Assert.That(result.Error.Key).IsNotEqualTo("UnknownType");
    }

    [Test] // 48
    [Arguments("sent-file-7731 is not json")]
    [Arguments("[\"sent-file-7731\"]")]
    public async Task S48_NotASchema_Stops_NamingTheFile_NotItsContent(string content)
    {
        File("broken.schema.json", content);

        var result = await Run(Make("{}", "broken.schema.json"));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsNotEqualTo("UnknownType");
        await Assert.That(result.Error.Message).Contains("broken.schema.json");
        await Assert.That(result.Error.ToString()).DoesNotContain("sent-file-7731");
    }

    [Test] // 49
    public async Task S49_AnUnknownWord_Stops_NamingItAndItsPlace()
    {
        File("typo.schema.json", "{\"type\":\"object\",\"properties\":{\"address\":{\"type\":\"object\",\"properties\":{\"street\":{\"type\":\"string\",\"minLenght\":1}}}}}");

        await Stops(Make("{}", "typo.schema.json"), "minLenght", "street");
    }

    [Test] // 50
    [Arguments("{\"type\":\"integer\",\"minLength\":1}", "minLength")]
    [Arguments("{\"type\":\"strin\"}", "strin")]
    public async Task S50_AWordOnTheWrongType_OrNoType_Stops(string field, string word)
    {
        File("wrong.schema.json", $"{{\"type\":\"object\",\"properties\":{{\"amount\":{field}}}}}");

        await Stops(Make("{}", "wrong.schema.json"), word, "amount");
    }

    [Test] // 51
    public async Task S51_ANameNotEndingInSchemaJson_SaysHowToNameIt()
    {
        File("createUser.json", User);

        await Stops(Make($"{{{Sent}}}", "createUser.json"), ".schema.json");
    }

    [Test] // 52
    public async Task S52_AFileNamedAsAPlangType_IsRefused()
    {
        File("text.schema.json", "{\"type\":\"string\"}");

        var result = await Run(Make("\"a\"", "text.schema.json"));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsNotEqualTo("UnknownType").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("text");
    }

    [Test] // 53
    [Arguments("n", false)]
    [Arguments("y", true)]
    public async Task S53_AFileOutsideTheApp_IsAskedFor(string typed, bool made)
    {
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(outside);
        try
        {
            var file = System.IO.Path.Combine(outside, "out.schema.json");
            System.IO.File.WriteAllText(file, One("name"));
            await Rooted();
            var asked = new System.IO.MemoryStream();
            foreach (var actor in new[] { App.actor.list.User, App.actor.list.System })
            {
                actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, global::app.channel.list.@this.Output,
                    asked, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
                actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, global::app.channel.list.@this.Input,
                    new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(typed + "\n")), global::app.channel.ChannelDirection.Input, ownsStream: true));
            }

            // an absolute path as a step writes one: // is the machine's root
            var result = await Run(Make("{\"name\": \"a\"}", "/" + file));

            await Assert.That(System.Text.Encoding.UTF8.GetString(asked.ToArray())).Contains("out.schema.json")
                .Because($"the user is asked. {Why(result)}");
            await Assert.That(result.Success).IsEqualTo(made).Because(Why(result));
        }
        finally { System.IO.Directory.Delete(outside, true); }
    }

    [Test] // 54
    public async Task S54_TheSameFile_IsReadOnce()
    {
        File("one.schema.json", One("name"));
        await Made("{\"name\": \"a\"}", "one.schema.json");
        RewriteUnseen("one.schema.json", "name", "nick");

        await Succeeds("variable.set(Name=%again%, Value=%request%, Type=\"one.schema.json\")");

        await Assert.That(await Text("again.name")).IsEqualTo("a");
    }

    [Test] // 55
    public async Task S55_AChangedFile_IsReadAgain_AndAValueMadeBeforeKeepsItsFields()
    {
        File("one.schema.json", One("name"));
        await Made("{\"name\": \"a\", \"nickname\": \"b\"}", "one.schema.json");
        File("one.schema.json", One("nickname"));
        System.IO.File.SetLastWriteTimeUtc(At("one.schema.json"), System.DateTime.UtcNow.AddMinutes(1));

        await Succeeds("variable.set(Name=%again%, Value=%request%, Type=\"one.schema.json\")");

        await Assert.That(await Text("again.nickname")).IsEqualTo("b");
        await Assert.That(await Text("form.name")).IsEqualTo("a");
        await Stops(["output.write(Data=%form.nickname%)"], "nickname");
    }

    [Test] // 56
    public async Task S56_TwoFirstUsesAtOnce_AreBothRight()
    {
        File("one.schema.json", One("name"));
        await Succeeds("variable.set(Name=%request%, Value={\"name\": \"a\"})");
        var first = await Ctx.Action("variable.set(Name=%one%, Value=%request%, Type=\"one.schema.json\")");
        var second = await Ctx.Action("variable.set(Name=%two%, Value=%request%, Type=\"one.schema.json\")");

        var results = await Task.WhenAll(Task.Run(() => first.Start(Ctx)), Task.Run(() => second.Start(Ctx)));

        foreach (var result in results) await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Type("one")).IsEqualTo("one");
        await Assert.That(await Type("two")).IsEqualTo("one");
    }

    [Test] // 57
    public async Task S57_ASubAppOverTheSameFolder_DoesntReadItAgain()
    {
        File("one.schema.json", One("name"));
        await Made("{\"name\": \"a\"}", "one.schema.json");
        RewriteUnseen("one.schema.json", "name", "nick");

        for (var i = 0; i < 20; i++)
        {
            await using var sub = App.actor.list.User.Sub(Dir);
            var context = sub.actor.list.User.Context;
            foreach (var step in Make("{\"name\": \"a\"}", "one.schema.json"))
                await (await (await context.Action(step)).Start(context)).IsSuccess();
            var name = await new global::app.type.item.variable.parser.@this("%form.name%", sub.type.list).Whole!.Start(context);
            await Assert.That((await name.Value())?.ToString()).IsEqualTo("a");
        }
    }
}
