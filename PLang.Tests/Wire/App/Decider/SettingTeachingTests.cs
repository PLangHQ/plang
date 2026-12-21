namespace PLang.Tests.App.Decider;

// A setting-typed slot describes itself to the writer: its type goes by the word a step names it by (signing.setting),
// and its description is its options line, then its prose — one rendering, for the Types line and the Settings section.
// A program that writes the setting still sees its values.
public class SettingTeachingTests
{
    private const string Options = "expiry: duration = 5m, nonce: count | ignore = count, hash: keccak256 | sha256 = keccak256.";

    private static global::app.@this Os() => global::PLang.Tests.Root.App(System.IO.Path.Combine(Fixture.Root(), "os")).Testing();

    // the setting's prose, as its module's teaching holds it: none when the file isn't there
    private static string Described()
    {
        var file = System.IO.Path.Combine(Fixture.Root(), "os", "system", "modules", "signing", "setting.description.md");
        return System.IO.File.Exists(file) && System.IO.File.ReadAllText(file).Trim() is { Length: > 0 } prose ? $"{Options} {prose}" : Options;
    }

    // a template rendered with the goal and the modules, as the writer's prompt is
    private static async Task<string> Rendered(string template, global::app.goal.@this goal, global::app.actor.context.@this context)
    {
        await context.Variable.Set(new global::app.data.@this("goal", goal, context: context));
        await context.Variable.Set(new global::app.data.@this("modules", context.App.module.list, context: context));
        var render = new global::app.module.ui.Render(context)
        {
            Template = (global::app.type.item.text.@this)template,
            IsFile = (global::app.type.item.@bool.@this)false,
        };
        var result = await new global::app.module.ui.code.Fluid().Render(render);
        return result.Success ? (await result.Value())!.ToString()! : $"render failed: {result.Error!.Message}";
    }

    private const string ReadSignature = """
{%- assign m = modules | where: "Name", "file" | first -%}{%- assign a = m.Action | where: "Name", "read" | first -%}{%- assign p = a.Property | where: "Name", "Signature" | first -%}
""";

    [Test]
    public async Task AFileReadsSignature_IsNamedByTheWordAStepNamesItBy()
    {
        await using var app = Os();
        var context = app.actor.list.User.Context;
        var goal = Make.Goal(context, "Start", "/Start.goal", Make.Step("read file 'config.plang'", 0));

        var signature = await Rendered(ReadSignature + "{{ p.Name }}{% unless p.Required %}?{% endunless %}: {{ p.Type }}", goal, context);

        await Assert.That(signature).IsEqualTo("Signature?: signing.setting");
    }

    [Test]
    public async Task AFileReadsSignature_TypesLine_IsItsOptionsThenItsProse()
    {
        await using var app = Os();
        var context = app.actor.list.User.Context;
        var goal = Make.Goal(context, "Start", "/Start.goal", Make.Step("read file 'config.plang'", 0));

        var line = await Rendered(ReadSignature + "- {{ p.Type }}{% if p.Type.Description %} — {{ p.Type.Description }}{% endif %}", goal, context);

        await Assert.That(line).IsEqualTo($"- signing.setting — {Described()}");
    }

    [Test]
    public async Task ASigningSettingStep_SettingsLine_IsTheSameRendering()
    {
        await using var app = Os();
        var context = app.actor.list.User.Context;
        var goal = Make.Goal(context, "Start", "/Start.goal", Make.Step("set %!signing.setting.nonce% to ignore", 0));
        await goal.Step.Scope(context);

        var line = await Rendered("{% for s in goal.Step %}{% for c in s.Setting %}- %!{{ c.Type }}% — {{ c.Type.Description }}{% endfor %}{% endfor %}", goal, context);

        await Assert.That(line).IsEqualTo($"- %!signing.setting% — {Described()}");
    }

    [Test]
    public async Task WritingTheSetting_WritesItsValues_NeverItsTeaching()
    {
        await using var app = Os();
        var context = app.actor.list.User.Context;

        var bound = await new global::app.type.item.variable.parser.@this("%!signing.setting%", context.App.type.list).Variable[0].Start(context);
        using var stream = new System.IO.MemoryStream();
        await (await context.App.type.list.Mime("text/plain").Encode(stream, bound, context)).IsSuccess();

        await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray()))
            .IsEqualTo("{\"expiry\":\"5m\",\"nonce\":\"count\",\"hash\":\"keccak256\",\"enabled\":true}");
    }
}
