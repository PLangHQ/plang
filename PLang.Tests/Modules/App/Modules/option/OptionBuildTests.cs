using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.option;

/// <summary>The build's walk asks each option without stopping: one that can't be read now is the run's to read, or is
/// said as a problem of its step, and is never thrown.</summary>
public class OptionBuildTests : NeverSetFixture
{
    // What a required option is given while another one is asked.
    private static string Fits(global::app.type.property.@this option) => (option.Type.Name, option.Name) switch
    {
        ("variable", _) => "%x%",
        ("number", _) => "1",
        ("bool", _) => "true",
        ("duration", _) => "\"1s\"",
        ("list", _) => "[]",
        ("dict", _) => "{}",
        (_, "Verb") => "\"read\"",
        (_, "When") => "\"before\"",
        (_, "Operator") => "\"==\"",
        (_, "Type") => "\"math\"",
        ("action", _) => "output.write(Data=\"a\")",
        _ => "\"a\"",
    };

    [Test]
    [Arguments("%unknown%")]                // nothing has set it
    [Arguments("%banana%")]                 // what is known of it is no value of most options
    [Arguments("\"none.schema.json\"")]     // nor is this one, written in the step; as a type, it names a file that isn't there
    [Arguments("5")]                        // no key of what is selected by one (a goal by its name)
    public async Task NoOptionOfTheCatalog_StopsTheBuildsWalk(string value)
    {
        var thrown = new List<string>();
        var unread = new List<string>();
        var walked = 0;
        foreach (var module in App.module.list.Items())
            foreach (var name in module.ActionNames)
                foreach (var option in module[name]!.Property)
                {
                    // a text that isn't a snapshot's written form isn't declined by the snapshot: its json reader throws
                    if (value == "%banana%" && option.Type.Name == "snapshot") continue;
                    var others = module[name]!.Property.Where(other => other.Required && other.Name != option.Name)
                        .Select(other => $"{other.Name}={Fits(other)}");
                    var formal = $"{module.Name}.{name}({string.Join(", ", others.Append($"{option.Name}={value}"))})";
                    // a clause stands after the action it belongs to
                    var action = await Read(formal) ?? await Read($"output.write(Data=\"a\"); {formal}");
                    if (action == null) { unread.Add($"{module.Name}.{name}.{option.Name}"); continue; }
                    walked++;
                    if (await Walk(action) is { } error) thrown.Add($"{formal}: {error.Key} {error.Message}");
                }

        await Assert.That(string.Join("\n", thrown)).IsEqualTo("");
        await Assert.That(walked).IsGreaterThan(300);
        // a list of actions takes no %variable%, refused as the step is read: every other option was walked
        if (value == "%unknown%") await Assert.That(string.Join(" ", unread)).IsEqualTo("on.error.Recovery");
    }

    // The last action of a step's code; null when the code doesn't read.
    private async Task<global::app.goal.step.action.@this?> Read(string formal)
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = formal };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(formal, Ctx);
        return read.Success ? ((global::app.goal.step.action.list.@this)read.Peek()).Items().Last() : null;
    }

    // The action walked as the build walks a step's, over a store of its own where %banana% is a text: what was thrown, or null.
    private async Task<global::app.error.@this?> Walk(global::app.goal.step.action.@this action)
    {
        using var scratch = new global::app.actor.context.@this(App, App.actor.list.System);
        await scratch.Variable.Set("banana", "banana");
        try
        {
            await action.Scope(scratch);
            await action.Build(scratch);
            return null;
        }
        catch (global::app.error.AppException stop) { return stop.Error; }
    }
}
