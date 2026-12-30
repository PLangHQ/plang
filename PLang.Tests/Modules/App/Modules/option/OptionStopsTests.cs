using PLang.Tests.App.Modules.llm;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.option;

/// <summary>Every option of every action, given what can't be read, stops the step with why. The catalog says which
/// there are, so an action is asked from its first day. What can't be read is a field its variable hasn't (one
/// nothing has set at all stops the step before its action), and, where the build's walk says an option can't be a text,
/// that text.</summary>
public class OptionStopsTests : NeverSetFixture
{
    // What a required option is given while another one is asked: the action's own where its type doesn't say enough.
    private static string Fits(string action, string option, string type) => (action, option, type) switch
    {
        ("list.query", "Query", _) => "{order: {}}",
        ("list.query", "List", _) => "[1]",
        ("crypto.verify", "Hash", _) => "\"sha256:ca978112ca1bbdcafac231b39a23dc4da786eff8147c4e72b9807785afee48bb\"",
        ("llm.query", "Message", _) => "[{Role: \"user\", Content: \"hi\"}]",
        ("on.event", "Event", _) => "%!app.module.timer.start.on.start%",
        ("snapshot.resume", "Snapshot", _) => "%snap%",
        ("file.append", "Path", _) => "\"a.txt\"",
        ("permission.give", "Identity", _) => "%me%",
        ("ui.render", "Template", _) => "\"hi\"",
        (_, "Url", _) => "\"http://127.0.0.1:1/a\"",
        (_, "App", _) when action.StartsWith("terminal.") => "\"//bin/true\"",
        (_, "ListName", _) => "%list%",
        (_, _, "variable") => "%x%",
        (_, _, "number") => "1",
        (_, _, "bool") => "true",
        (_, _, "duration") => "\"1s\"",
        (_, _, "list") => "[]",
        (_, _, "dict") => "{}",
        (_, "Verb", _) => "\"read\"",
        (_, "When", _) => "\"before\"",
        (_, "Operator", _) => "\"==\"",
        (_, "Type", _) => "\"math\"",
        (_, _, "action") => "output.write(Data=\"a\")",
        _ when action.StartsWith("math.") => "7",
        _ => "\"a\"",
    };

    // The option that has to be there too before the action comes to the one asked.
    private static string? Beside(string option) => option switch
    {
        "on.error.RetryOver" => "RetryCount=1",
        "signing.verify.Contracts" => "Data=%signed%",
        "http.request.StreamAs" or "http.request.MaxSSEBufferSize" => "OnStream=output.write(Data=\"a\")",
        _ => null,
    };

    // The ones that don't stop, and why not.
    private static readonly Dictionary<string, string> Stays = new()
    {
        ["browser.send.Data"] = "asked once the browser is there: none is open here",
        ["window.open.Url"] = "asked once the browser is there: none is open here",
        ["window.call.Name"] = "asked once the window is there: none is open here",
        ["window.call.Parameter"] = "asked once the window is there: none is open here",
        ["window.navigate.Url"] = "asked once the window is there: none is open here",
        ["window.post.Data"] = "asked once the window is there: none is open here",
        ["screen.draw.Data"] = "asked once the screen is there: none is open here",
        ["screen.send.Data"] = "asked once the screen is there: none is open here",
        ["terminal.send.Data"] = "asked once the program is there: none is open here",
        ["crypto.encrypt.Input"] = "the action refuses every step: plang can't encrypt yet",
        ["crypto.decrypt.Input"] = "the action refuses every step: plang can't decrypt yet",
        ["identity.export.Name"] = "the action refuses every step until there are critical actions",
        ["assert.compare.Right"] = "asked only with an operator: with none, the left is what counts",
        ["assert.compare.Message"] = "asked only when the assert fails",
        ["condition.if.Right"] = "asked only with an operator: with none, the left is what counts",
        ["condition.elseif.Right"] = "asked only with an operator: with none, the left is what counts",
        ["crypto.verify.Algorithm"] = "asked only for a hash that names none",
        ["db.select.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.insert.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.create.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.update.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.delete.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.upsert.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.execute.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.query.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.alter.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.drop.Sql"] = "SQL that is a variable is refused, whatever it holds",
        ["db.create.Value"] = "asked once it runs as a step of Setup: none runs here",
        ["db.alter.Value"] = "asked once it runs as a step of Setup: none runs here",
        ["db.drop.Value"] = "asked once it runs as a step of Setup: none runs here",
        ["db.source.Name"] = "asked once it runs as a step of Setup: none runs here",
        ["db.source.Path"] = "asked once it runs as a step of Setup: none runs here",
        ["db.source.Kind"] = "asked once it runs as a step of Setup: none runs here",
        ["db.source.Setup"] = "asked once it runs as a step of Setup: none runs here",
        ["build.load.Path"] = "never asked: the build that loads is the app's own",
        ["llm.decider.State"] = "asked only with a question: with none, nothing is sent",
        ["test.tag.Tags"] = "asked by the build, never by a run",
        ["on.event.Event"] = "stops in the event's own words, naming the variable",
        ["module.add.Namespace"] = "asked once the dll is there: OptionFirstTests gives it one",
    };

    [Test]
    public async Task AnOptionThatCantBeRead_StopsTheStep()
    {
        var wrong = new List<string>();
        var asked = 0;
        foreach (var module in App.module.list.Items().ToList())
            foreach (var name in module.ActionNames.ToList())
                foreach (var option in module[name]!.Property.ToList())
                {
                    // a name slot takes the name, whatever it holds; an action in an option is the program's, never a variable's
                    if (option.Type.Name is "variable" or "action" || $"{module.Name}.{name}.{option.Name}" == "on.error.Recovery") continue;
                    foreach (var value in new[] { "%form.nothing%", "%banana%" })
                    {
                        // a text that isn't a snapshot's written form isn't declined by the snapshot: its json reader throws
                        if (value == "%banana%" && option.Type.Name == "snapshot") continue;
                        var action = $"{module.Name}.{name}";
                        var others = module[name]!.Property.Where(other => other.Required && other.Name != option.Name)
                            .Select(other => $"{other.Name}={Fits(action, other.Name, other.Type.Name)}");
                        if (Beside($"{action}.{option.Name}") is { } beside) others = others.Append(beside);
                        var formal = $"{action}({string.Join(", ", others.Append($"{option.Name}={value}"))})";
                        await InAnEndedSubApp(async () =>
                        {
                            if (await Went(formal, value) is not { } went) return;
                            asked++;
                            if (went.Length > 0 && !Stays.ContainsKey($"{action}.{option.Name}")) wrong.Add($"{(option.Member is System.Reflection.PropertyInfo { PropertyType.IsGenericType: true } ? "" : "[plain] ")}{went} <= {formal}");
                        });
                    }
                }

        await Assert.That(string.Join("\n", wrong)).IsEqualTo("").Because("each of these goes on:\n" + string.Join("\n", wrong) + "\n");
        await Assert.That(asked).IsGreaterThan(400);
    }

    // How the step of formal went: "" when it stopped with why its option can't be read, null when the option takes value.
    private async Task<string?> Went(string formal, string value)
    {
        LlmTestHelper.SetupMockHttp(App).Handler = _ =>
            Task.FromResult(LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("hello")));
        await App.GivePrograms();
        if (formal.StartsWith("test.")) App.Testing();
        await Goal("a", "output.write(Data=\"a\")");
        await Goal("Before", "snapshot.save(); variable.set(Name=%snap%, Value=%!data%)", "identity.get(); variable.set(Name=%me%, Value=%!data%)");
        foreach (var before in new[] { "variable.set(Name=%banana%, Value=\"banana\")", "variable.set(Name=%list%, Value=[\"a\"])",
            "variable.set(Name=%form%, Value={\"name\": \"a\"})" })
            await Run(before);
        await App.goal.list.Items().Single(goal => goal.Name == "Before").Start(Ctx);
        await Ctx.Variable.Set("signed", await (await Ctx.Action("signing.sign(Data=%banana%)")).Start(Ctx));

        // a clause follows an action: on.error one that fails, any other one that goes well
        string[] steps = [formal, $"error.throw(Message=\"boom\", Key=\"Boom\"); {formal}", $"output.write(Data=\"a\"); {formal}"];
        if (formal.StartsWith("on.cache") || formal.StartsWith("on.timeout")) steps = [steps[2]];
        foreach (var code in steps)
        {
            var step = new global::app.goal.step.@this(App.type.list) { Text = code };
            var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(code, Ctx);
            if (!read.Success) { if (code == steps[^1]) return "UNREAD " + read.Error!.Message; continue; }
            using var scratch = new global::app.actor.context.@this(App, App.actor.list.System);
            await scratch.Variable.Set("banana", "banana");
            var refused = await ((global::app.goal.step.action.list.@this)read.Peek()).Items().Last().Scope(scratch);
            if (value == "%banana%" && refused.Count == 0) return null;
            try
            {
                var result = await (await Goal("Start", code)).Start(Ctx).WaitAsync(System.TimeSpan.FromSeconds(5));
                var errors = result.Error == null ? [] : new[] { result.Error }.Concat(result.Error.list).ToList();
                return errors.Any(error => value != "%banana%" ? error.Message.Contains("form.nothing") : refused.Any(why => why.Message.EndsWith(error.Message))) ? ""
                    : result.Success ? "WENT ON" : $"{result.Error!.Key} {result.Error.Message}";
            }
            catch (System.TimeoutException) { return "HANGS"; }
            catch (global::app.error.AppException stop) { return "THROWN " + stop.Error.Message; }
        }
        return null;
    }
}
