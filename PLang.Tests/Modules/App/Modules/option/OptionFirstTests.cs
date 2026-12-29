using PLang.Tests.App.Modules.llm;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.option;

/// <summary>An action reads every option before it starts anything: with one that can't be read, whichever it is, no
/// program runs, nothing is sent, nobody is asked and nothing is changed.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class OptionFirstTests : NeverSetFixture
{
    private int _sent;
    private Asked _asked = new();
    // the app whose person is asked about a file outside it: the test's, once it is a root of its own
    private global::app.@this? _root;

    private string Outside => Dir + "-outside.txt";

    private string Marker => System.IO.Path.Combine(Dir, "ran.txt");

    // An input that answers "yes", and knows whether it was asked.
    private sealed class Asked() : System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("yes\nyes\nyes\n"))
    {
        public bool Was { get; private set; }

        public override int Read(byte[] buffer, int offset, int count) { Was = true; return base.Read(buffer, offset, count); }

        public override System.Threading.Tasks.ValueTask<int> ReadAsync(System.Memory<byte> buffer, System.Threading.CancellationToken token = default)
        {
            Was = true;
            return base.ReadAsync(buffer, token);
        }
    }

    // The action with what it needs to start, each option it is given, and what stands around it in the step.
    private static (string Before, (string Name, string Value)[] Given, string After) Action(string action) => action switch
    {
        "terminal.open" => ("", [("App", "\"//bin/sh\""), ("Parameter", "[\"-c\", \"echo ran > ran.txt\"]")], ""),
        "llm.query" => ("", [("Message", "[{Role: \"user\", Content: \"hi\"}]")], ""),
        "output.ask" => ("", [("Question", "\"well?\"")], ""),
        "http.request" => ("", [("Url", "\"http://127.0.0.1:1/a\""), ("Body", "%outside%"), ("OnStream", "output.write(Data=\"a\")")], ""),
        "http.upload" => ("", [("Url", "\"http://127.0.0.1:1/a\""), ("Content", "%outside%")], ""),
        "http.download" => ("", [("Url", "\"http://127.0.0.1:1/a\"")], ""),
        "on.error" => ("error.throw(Message=\"boom\", Key=\"Boom\"); ",
            [("RetryCount", "1"), ("Order", "\"GoalFirst\""), ("Recovery", "[variable.set(Name=%started%, Value=true), error.throw(Message=\"again\")]")], ""),
        "on.cache" => ("variable.set(Name=%started%, Value=true); ", [("Duration", "\"1m\"")], ""),
        "module.add" => ("", [("Path", "\"TypeProvider.dll\"")], ""),
        "snapshot.resume" => ("", [("Snapshot", "%snap%")], ""),
        "loop.foreach" => ("", [("Collection", "[1]"), ("Parallel", "true")], "; file.save(Path=\"ran.txt\", Value=\"ran\")"),
        "list.add" => ("", [("ListName", "%started%"), ("Value", "\"a\"")], ""),
        _ => throw new System.ArgumentException(action),
    };

    // The step of action, option given value (none: as it needs to start).
    private static string Step(string action, string? option = null, string? value = null)
    {
        var (before, given, after) = Action(action);
        var options = given.Where(one => one.Name != option).Select(one => $"{one.Name}={one.Value}");
        if (option != null) options = options.Append($"{option}={value}");
        return $"{before}{action}({string.Join(", ", options)}){after}";
    }

    /// <summary>The step of <paramref name="formal"/> run. What a step here may start, watched: a program, a request, a question, a dll's types, a run gone on with,
    /// and %started%. Answers whether any was.</summary>
    private async Task<(bool Started, global::app.data.@this Result)> Watch(string formal)
    {
        LlmTestHelper.SetupMockHttp(App).Handler = _ =>
        {
            _sent++;
            return Task.FromResult(LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("hello")));
        };
        await App.GivePrograms();
        _asked = new();
        foreach (var channels in new[] { App.actor.list.User.Channel, _root?.actor.list.System.Channel }.OfType<global::app.channel.list.@this>())
            channels.Register(new global::app.channel.type.stream.@this(channels, global::app.channel.list.@this.Input, _asked,
                global::app.channel.ChannelDirection.Input, ownsStream: false) { Mime = "text/plain" });
        System.IO.File.WriteAllText(Outside, "a");
        await Ctx.Variable.Set("outside", new global::app.type.item.file.@this(new global::app.type.item.path.file.@this(
            Outside, App.type.list["path"].Kinded("file")).Relative(Ctx), Ctx));
        System.IO.File.Copy(System.IO.Path.Combine(System.AppContext.BaseDirectory, "..", "..", "..", "..", "Shared", "Fixtures", "dlls", "TypeProvider.dll"),
            System.IO.Path.Combine(Dir, "TypeProvider.dll"), overwrite: true);
        // a run saved, and what it goes on with: its marker, taken away again before the step
        var saved = await (await Goal("Save", "snapshot.save(); variable.set(Name=%snap%, Value=%!data%)",
            "file.save(Path=\"ran.txt\", Value=\"ran\")")).Start(Ctx);
        await Assert.That(saved.Success).IsTrue().Because(Why(saved));
        System.IO.File.Delete(Marker);
        await Ctx.Variable.Set("form", new Dictionary<string, object?> { ["name"] = "a" });
        var types = App.type.list.Items().Count();

        var result = await (await Goal("Start", formal)).Start(Ctx).WaitAsync(System.TimeSpan.FromSeconds(10));
        await App.actor.list.User.Task.Wait();
        if (formal.StartsWith("terminal.")) await Task.Delay(150);   // the program is on its own once it is open

        return (_sent > 0 || _asked.Was || System.IO.File.Exists(Marker) || App.type.list.Items().Count() != types
            || await IsSet("started"), result);
    }

    // what a request or an upload sends is in a file outside the app, which the person is asked about
    private async Task Sends(string action)
    {
        if (action is not ("http.request" or "http.upload")) return;
        await Rooted();
        _root = App;
    }

    [After(Test)]
    public void Cleanup() => System.IO.File.Delete(Outside);

    private static readonly string[] Actions = ["terminal.open", "llm.query", "output.ask", "http.request", "http.upload",
        "http.download", "on.error", "on.cache", "module.add", "snapshot.resume", "loop.foreach", "list.add"];

    public static IEnumerable<string> Each() => Actions;

    // what is watched is what the action starts: with nothing wrong, it is seen
    [Test]
    [MethodDataSource(nameof(Each))]
    public async Task WithNothingWrong_ItStarts(string action)
    {
        await Sends(action);

        var (started, result) = await Watch(Step(action));

        if (_root != null) await Assert.That(_asked.Was).IsTrue().Because("the person is asked about the file outside the app");

        await Assert.That(started).IsTrue().Because($"{Step(action)}: {Why(result)}");
    }

    [Test]
    [MethodDataSource(nameof(Each))]
    public async Task WithAnyOptionUnread_NothingIsStarted(string action)
    {
        await Sends(action);
        var (module, name) = (action.Split('.')[0], action.Split('.')[1]);
        var wrong = new List<string>();
        foreach (var option in App.Module(module)![name]!.Property.ToList())
        {
            // a name slot takes the name, whatever it holds; an action in an option is the program's, never a variable's
            if (option.Type.Name is "variable" or "action" || $"{action}.{option.Name}" == "on.error.Recovery") continue;
            var formal = Step(action, option.Name, "%form.nothing%");
            await InAnEndedSubApp(async () =>
            {
                _sent = 0;
                var (started, result) = await Watch(formal);
                if (started) wrong.Add($"started: {formal} ({Why(result)})");
                if (result.Error?.list.Prepend(result.Error).Any(error => error.Message.Contains("form.nothing")) != true) wrong.Add($"went on: {formal} ({Why(result)})");
            });
        }

        await Assert.That(string.Join("\n", wrong)).IsEqualTo("").Because("\n" + string.Join("\n", wrong) + "\n");
    }
}
