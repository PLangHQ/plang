using System.Text.Json;
using app.test;
using app.Utils;

namespace PLang.Tests.App.Tester;

/// <summary>
/// Batch 8 — test.discover action.
/// C# handler: filesystem walk + .pr parsing. Inputs: Path (default "."), Pattern
/// (default "*.test.goal"). Returns List&lt;global::app.test.@this&gt; with file path, entry goal,
/// .pr path, tags, status.
///
/// Freshness uses Goal.Hash (SHA-256 over Name + Steps.Text, [Store]-persisted in
/// .pr). Comment-only edits to a .goal DO NOT trigger stale — only Name/Step.Text
/// changes do. This is intentional: comments and whitespace shouldn't force rebuilds.
///
/// Auto-tags come from [RequiresCapability] on action handlers. Tags propagate across
/// sub-goals reached via static goal.call chains; dynamic goal names (via %var%) are
/// not traversed.
/// </summary>
public class DiscoverActionTests
{
    private string _tempDir = null!;
    private global::app.@this _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-discover-" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir).Testing();
    }

    [After(Test)]
    public async Task Teardown()
    {
        await _app.DisposeAsync();
        if (System.IO.Directory.Exists(_tempDir))
            System.IO.Directory.Delete(_tempDir, true);
    }

    // Variant that lets the caller pass fully-constructed Data parameters (with Type hints).
    private async Task<string> CreateTestFileWithAction(string relativePath, string goalName, string[] stepTexts,
        (string module, string actionName, List<Data> parameters)[] actions,
        string? prBuilderVersion = null)
    {
        var normalized = actions.Select(a => (a.module, a.actionName,
            a.parameters.Select(p => (p.Name, (object?)p.Peek())).ToArray())).ToArray();
        return await CreateTestFile(relativePath, goalName, stepTexts, normalized, prBuilderVersion,
            preConstructedParams: actions);
    }

    // Creates a .test.goal file and a matching .pr that share the same Goal.Hash.
    // Returns the relative path (forward slashes).
    private async Task<string> CreateTestFile(string relativePath, string goalName, string[] stepTexts,
        (string module, string actionName, (string name, object? value)[] parameters)[]? actions = null,
        string? prBuilderVersion = null,
        bool corruptHash = false,
        bool prMissing = false,
        (string module, string actionName, List<Data> parameters)[]? preConstructedParams = null)
    {
        actions ??= stepTexts.Select(_ => ("variable", "set",
            new (string, object?)[] { ("Name", "x"), ("Value", 1) })).ToArray();

        var absFile = System.IO.Path.Combine(_tempDir, relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
        var absDir = System.IO.Path.GetDirectoryName(absFile)!;
        System.IO.Directory.CreateDirectory(absDir);

        // Write .goal text matching Goal.Parse's format.
        var goalText = new System.Text.StringBuilder();
        goalText.AppendLine(goalName);
        foreach (var text in stepTexts)
            goalText.AppendLine("- " + text);
        System.IO.File.WriteAllText(absFile, goalText.ToString());

        if (prMissing) return relativePath;

        // Build the goal+steps through Make (the real construction path — born with context),
        // never a hand-rolled new Goal/GoalSteps. Make.Goal serializes to .pr the same shape.
        var stepDefs = new List<global::PLang.Tests.Shared.Make.StepDef>();
        for (int i = 0; i < stepTexts.Length; i++)
        {
            var actionSpec = actions[i];
            var action = (preConstructedParams != null && i < preConstructedParams.Length)
                ? global::PLang.Tests.Shared.Make.Action(_app.actor.list.User.Context, actionSpec.module, actionSpec.actionName,
                    preConstructedParams[i].parameters.Select(d => (d.Name, (object?)d)).ToArray())
                : global::PLang.Tests.Shared.Make.Action(_app.actor.list.User.Context, actionSpec.module, actionSpec.actionName, actionSpec.parameters);
            stepDefs.Add(global::PLang.Tests.Shared.Make.Step(stepTexts[i], action));
        }
        var goal = global::PLang.Tests.Shared.Make.Goal(_app.actor.list.User.Context, goalName, "/" + relativePath, stepDefs.ToArray());
        goal.BuilderVersion = prBuilderVersion;
        // Snapshot the canonical hash. If corruptHash, mutate one step text AFTER
        // the hash is locked in, so the stored .pr's hash diverges from a fresh parse.
        var _ = goal.Hash;

        // The build pass stamps the goal's build-birth facts (test.tag → goal.Tag), building each step inside
        // the goal's frame, as the build's step check does.
        var buildContext = _app.actor.list.User.Context;
        await using (buildContext.call.Push(goal, await buildContext.call.Setting()))
            foreach (var step in goal.Step.Items())
                await step.Code.Build(buildContext);

        var prDir = System.IO.Path.Combine(absDir, ".build");
        System.IO.Directory.CreateDirectory(prDir);
        var prFile = System.IO.Path.Combine(prDir,
            System.IO.Path.GetFileNameWithoutExtension(absFile).ToLowerInvariant() + ".pr");

        // Store the .pr with a deliberately bogus hash so the freshness check flips stale.
        if (corruptHash)
            goal.Hash = "0000000000000000000000000000000000000000000000000000000000000000";

        // The goal writes its OWN .pr — the Store view through the plang serializer, as goalsSave does.
        System.IO.File.WriteAllText(prFile, await _app.actor.list.User.Context.Pr(goal));

        return relativePath;
    }

    private Task<List<global::app.test.@this>> Discover(string path = ".", bool recursive = true) => Discover([path], recursive);

    private async Task<List<global::app.test.@this>> Discover(string[] paths, bool recursive = true)
    {
        var user = _app.actor.list.User.Context;
        var action = new global::app.module.test.discover(user) { Path = global::PLang.Tests.Paths.Of(user, paths),
            Pattern = new global::app.data.@this<global::app.type.item.text.@this>("Pattern", "*.test.goal", context: _app.actor.list.User.Context),
            Subfolder = new global::app.data.@this<global::app.type.item.choice.@this<global::app.type.item.path.subfolder>>("Subfolder",
                _app.actor.list.User.Context.Choice(recursive ? global::app.type.item.path.subfolder.include : global::app.type.item.path.subfolder.skip), context: _app.actor.list.User.Context)
        };
        var result = await action.Start();
        return result.GetValue<List<global::app.test.@this>>() ?? new List<global::app.test.@this>();
    }

    // A .pr in a shape this builder doesn't write never loads as an empty goal: any key the reader
    // doesn't know, or a goal with no name, is refused — the test is Stale, and its reason names the
    // key and says to rebuild.
    [Test]
    [Arguments("{\"name\":\"Start\",\"steps\":[]}", "key 'steps' isn't in this .pr format")]
    [Arguments("{\"GoalName\":\"Start\",\"GoalSteps\":[]}", "key 'GoalName' isn't in this .pr format")]
    [Arguments("{\"step\":[]}", "it has no 'name'")]
    [Arguments("{\"name\":\"Start\",\"step\":[{\"index\":0,\"text\":\"a\",\"actions\":[]}]}", "step key 'actions' isn't in this .pr format")]
    [Arguments("{\"name\":\"Start\",\"step\":[{\"index\":0,\"text\":\"a\",\"ModuleType\":\"x\",\"action\":[]}]}", "step key 'ModuleType' isn't in this .pr format")]
    [Arguments("{\"name\":\"Start\",\"step\":[{\"index\":0,\"text\":\"a\",\"code\":[{\"module\":\"variable\",\"name\":\"set\",\"parameters\":[]}]}]}", "action key 'parameters' is now 'property'")]
    [Arguments("{\"name\":\"Start\",\"step\":[{\"index\":0,\"text\":\"a\",\"action\":[]}]}", "step key 'action' isn't in this .pr format")]
    public async Task Discover_OldFormatPr_IsStaleWithTheReason(string pr, string reason)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(_tempDir, "Old.test.goal"), "Start\n- a\n");
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_tempDir, ".build"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(_tempDir, ".build", "old.test.pr"), pr);

        var test = (await Discover()).Single();

        await Assert.That(test.Status).IsEqualTo(global::app.test.Status.Stale);
        await Assert.That(test.StatusReason?.ToString()).IsEqualTo("the .pr didn't read");
        await Assert.That(test.Error?.Message).Contains(reason);
        await Assert.That(test.Error?.Message).Contains("built by an older builder. Rebuild the goal.");
    }

    // Walks the tree of *.test.goal files under the target path; every match surfaces
    // in the returned List<global::app.test.@this>.
    [Test]
    public async Task Discover_RecursiveWalk_FindsAllTestGoalFiles()
    {
        await CreateTestFile("Foo.test.goal", "Start", new[] { "set %x% = 1" });
        await CreateTestFile("sub/Bar.test.goal", "Start", new[] { "set %x% = 2" });
        await CreateTestFile("sub/deep/Baz.test.goal", "Start", new[] { "set %x% = 3" });

        var files = await Discover();

        await Assert.That(files.Count).IsEqualTo(3);
        await Assert.That(files.Any(f => f.Goal.Path!.ToString().EndsWith("Foo.test.goal"))).IsTrue();
        await Assert.That(files.Any(f => f.Goal.Path!.ToString().EndsWith("Bar.test.goal"))).IsTrue();
        await Assert.That(files.Any(f => f.Goal.Path!.ToString().EndsWith("Baz.test.goal"))).IsTrue();
    }

    // A .goal with no matching .pr in .build/ → global::app.test.Status.Stale with reason "no .pr".
    // A fresh hash says only that the words didn't change: a .pr whose saved code no longer holds against today's
    // catalogue (a type that is no type any more, a frozen default no action takes) is Stale, saying why.
    [Test]
    public async Task Discover_APrWhoseCodeNoLongerHolds_IsStaleWithItsReason()
    {
        await CreateTestFile("Old.test.goal", "Start", new[] { "set %x% as json" },
            new[] { ("variable", "set", new (string, object?)[] { ("Name", "x"), ("Value", "{}"), ("Type", "json") }) });

        var test = (await Discover()).Single();

        await Assert.That(test.Status).IsEqualTo(global::app.test.Status.Stale);
        await Assert.That(test.StatusReason?.ToString()).IsEqualTo("rebuild needed");
        await Assert.That(test.Error?.Message).Contains("json");
    }

    // Several paths are each found, in the order named (`--test.path=["b","a/Foo.test.goal"]`); a path named in none
    // of them is left out.
    [Test]
    public async Task Discover_SeveralPaths_FindsEachsTestsInTheOrderNamed()
    {
        await CreateTestFile("a/Foo.test.goal", "Start", new[] { "set %x% = 1" });
        await CreateTestFile("b/Bar.test.goal", "Start", new[] { "set %x% = 2" });
        await CreateTestFile("c/Baz.test.goal", "Start", new[] { "set %x% = 3" });

        var files = await Discover(["b", "a/Foo.test.goal"]);

        await Assert.That(files.Select(f => System.IO.Path.GetFileName(f.Goal.Path!.ToString())).ToList())
            .IsEquivalentTo(new[] { "Bar.test.goal", "Foo.test.goal" }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    // A root that is a test file is that one test (`plang --test sub/Bar.test.goal`).
    [Test]
    public async Task Discover_ATestFileAsTheRoot_IsThatOneTest()
    {
        await CreateTestFile("Foo.test.goal", "Start", new[] { "set %x% = 1" });
        await CreateTestFile("sub/Bar.test.goal", "Start", new[] { "set %x% = 2" });

        var files = await Discover("sub/Bar.test.goal");

        await Assert.That(files.Count).IsEqualTo(1);
        await Assert.That(files[0].Goal.Path!.ToString()).EndsWith("Bar.test.goal");
    }

    [Test]
    public async Task Discover_NoPrFile_MarksStaleWithReasonNoPr()
    {
        await CreateTestFile("Foo.test.goal", "Start", new[] { "set %x% = 1" }, prMissing: true);

        var files = await Discover();
        var file = files.Single();

        await Assert.That(file.Status).IsEqualTo(global::app.test.Status.Stale);
        await Assert.That(file.StatusReason?.Clr<string>()).IsEqualTo("no .pr");
    }

    // Fresh Goal.Hash (from current .goal) differs from the hash stored in the .pr
    // (Name or Step.Text changed since last build) → global::app.test.Status.Stale with reason
    // "rebuild needed". Comment-only edits do NOT trigger stale.
    [Test]
    public async Task Discover_GoalAndPrHashMismatch_MarksStaleRebuildNeeded()
    {
        await CreateTestFile("Foo.test.goal", "Start", new[] { "set %x% = 1" }, corruptHash: true);

        var files = await Discover();
        var file = files.Single();

        await Assert.That(file.Status).IsEqualTo(global::app.test.Status.Stale);
        await Assert.That(file.StatusReason?.Clr<string>()).IsEqualTo("rebuild needed");
    }

    // Scans .pr for test.tag actions, collects their Tags parameter into the test's
    // user-tag set. Multiple test.tag actions accumulate.
    [Test]
    public async Task Discover_UserTags_ExtractedFromTestTagActionInPr()
    {
        await CreateTestFile("Foo.test.goal", "Start",
            new[] { "set test tag 'http', 'fast'", "set test tag 'slow'", "set %x% = 1" },
            new (string, string, (string, object?)[])[]
            {
                ("test", "tag", new (string, object?)[] { ("Tags", new List<object?> { "http", "fast" }) }),
                ("test", "tag", new (string, object?)[] { ("Tags", new List<object?> { "slow" }) }),
                ("variable", "set", new (string, object?)[] { ("Name", "x"), ("Value", 1) })
            });

        var files = await Discover();
        var file = files.Single();

        await file.Tags.Contains(new global::app.type.item.tag.@this("http", _app.type.list[typeof(global::app.type.item.tag.@this)]), _app.actor.list.User.Context).IsTrue();
        await file.Tags.Contains(new global::app.type.item.tag.@this("fast", _app.type.list[typeof(global::app.type.item.tag.@this)]), _app.actor.list.User.Context).IsTrue();
        await file.Tags.Contains(new global::app.type.item.tag.@this("slow", _app.type.list[typeof(global::app.type.item.tag.@this)]), _app.actor.list.User.Context).IsTrue();
    }

    // For each action in the .pr, resolves the handler class (via App.Modules.
    // GetCodeGenerated) and reads [RequiresCapability] via reflection. Capabilities
    // union into the test's auto-tag set. e.g. a test using http.request gains "network".
    [Test]
    public async Task Discover_AutoTags_ExtractedFromHandlerAttributes()
    {
        await CreateTestFile("Foo.test.goal", "Start",
            new[] { "http get https://example.com" },
            new (string, string, (string, object?)[])[]
            {
                ("http", "request", new (string, object?)[] { ("Url", "https://example.com") })
            });

        var files = await Discover();
        var file = files.Single();

        await file.Tags.Contains(new global::app.type.item.tag.@this("network", _app.type.list[typeof(global::app.type.item.tag.@this)]), _app.actor.list.User.Context).IsTrue();
    }

    // Sub-goal reached via static goal.call: its actions' capabilities propagate up
    // to the caller test. Test uses goal.call "Helper" where Helper uses http.request
    // → test gains "network" auto-tag even though its own entry goal doesn't use http.
    [Test]
    public async Task Discover_AutoTags_TraverseSubGoals_UnionsAcrossCallChain()
    {
        // Register a Helper goal in the App (not a separate .test.goal) that uses http.
        var helper = new Goal(_app.type.list)
        {
            Name = "Helper",
            Path = global::app.type.item.path.@this.Resolve("/Helper.goal", _app.actor.list.User.Context),
            Step = new GoalSteps(_app.type.list)
            {
                new Step(_app.type.list)
                {
                    Index = 0, Text = "http get",
                    Code = new StepActions(_app.type.list)
                    {
                        new PrAction(_app.type.list)
                        {
                            Module = _app.actor.list.User.Context.App.Module("http"), Name = "request",
                            Property = global::PLang.Tests.Shared.Make.Properties(new List<Data> { new("Url", "https://example.com", context: _app.actor.list.User.Context) })
                        }
                    }
                }
            }
        };
        _app.goal.list.Add(helper);

        await CreateTestFileWithAction("Foo.test.goal", "Start",
            new[] { "call Helper" },
            new (string module, string actionName, List<Data> parameters)[]
            {
                ("goal", "call", new List<Data>
                {
                    new("Name", "Helper", context: _app.actor.list.User.Context)
                })
            });

        var files = await Discover();
        var file = files.Single();

        await file.Tags.Contains(new global::app.type.item.tag.@this("network", _app.type.list[typeof(global::app.type.item.tag.@this)]), _app.actor.list.User.Context).IsTrue();
    }

    // Config.Include=["fast"]: tests without the "fast" tag are returned as
    // global::app.test.Status.Skipped — not removed from the list, so the run reports them as
    // skipped (CI visibility).
    [Test]
    public async Task Discover_IncludeFilter_NonMatchingTests_MarkedSkipped()
    {
        await (await _app.actor.list.System.Setting.Flag("app.test.setting", new Dictionary<string, object?> { ["include"] = new List<object?> { "fast" } }, _app.actor.list.System.Context)).IsSuccess();
        await CreateTestFile("Foo.test.goal", "Start", new[] { "set %x% = 1" });  // no tags

        var files = await Discover();
        var file = files.Single();

        await Assert.That(file.Status).IsEqualTo(global::app.test.Status.Skipped);
    }

    // Config.Exclude=["slow"]: tests carrying the "slow" tag are returned as
    // global::app.test.Status.Skipped.
    [Test]
    public async Task Discover_ExcludeFilter_MatchingTests_MarkedSkipped()
    {
        await _app.actor.list.System.Setting.Flag("app.test.setting", new Dictionary<string, object?> { ["exclude"] = new List<object?> { "slow" } }, _app.actor.list.System.Context);
        await CreateTestFile("Foo.test.goal", "Start",
            new[] { "set test tag 'slow'", "set %x% = 1" },
            new (string, string, (string, object?)[])[]
            {
                ("test", "tag", new (string, object?)[] { ("Tags", new List<object?> { "slow" }) }),
                ("variable", "set", new (string, object?)[] { ("Name", "x"), ("Value", 1) })
            });

        var files = await Discover();
        var file = files.Single();

        await Assert.That(file.Status).IsEqualTo(global::app.test.Status.Skipped);
    }

    // Filter composition: Include=["http"], Exclude=["slow"]. A test tagged
    // [http, slow] ends up Skipped — exclude wins on conflict.
    // (independent — boundary, locks the filter-order semantics)
    [Test]
    public async Task Discover_IncludeAndExclude_ExcludeAppliedAfterInclude()
    {
        await _app.actor.list.System.Setting.Flag("app.test.setting", new Dictionary<string, object?> { ["include"] = new List<object?> { "http" } }, _app.actor.list.System.Context);
        await _app.actor.list.System.Setting.Flag("app.test.setting", new Dictionary<string, object?> { ["exclude"] = new List<object?> { "slow" } }, _app.actor.list.System.Context);
        await CreateTestFile("Foo.test.goal", "Start",
            new[] { "set test tag 'http', 'slow'", "set %x% = 1" },
            new (string, string, (string, object?)[])[]
            {
                ("test", "tag", new (string, object?)[] { ("Tags", new List<object?> { "http", "slow" }) }),
                ("variable", "set", new (string, object?)[] { ("Name", "x"), ("Value", 1) })
            });

        var files = await Discover();
        var file = files.Single();

        await Assert.That(file.Status).IsEqualTo(global::app.test.Status.Skipped);
    }

    // Robustness: a path that doesn't exist does not throw; returns empty list.
    // Logged for diagnostics but not fatal — discovery is non-destructive.
    // (independent — robustness)
    [Test]
    public async Task Discover_NonExistentPath_ReturnsEmptyList_NoError()
    {
        var files = await Discover("does-not-exist");
        await Assert.That(files.Count).IsEqualTo(0);
    }
}
