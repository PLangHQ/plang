// Goes to PLang.Tests/Modules/App/Modules/builder/BuiltGoalWalkTests.cs (the test designer's to place).
// Run: copy it there, then `./dev.sh test BuiltGoalWalkTests`. About 15 s at load 60 once built. No key, no network, writes
// nothing. Clean is a pass. Until the builder rebuilds them, four goals are refused and should be, their .pr being older
// than their .goal: AFieldTheSchemaDoesntHave, AnAddressNotSent, ATypeMisspeltIsNotFreeWords, TheShortFormMakesTheFields.
// Any other refusal is a right goal stopped. It walks the steps that have code; a step built anew is checked the same way.
using ZzGoal = app.goal.@this;
using ZzPath = app.type.item.path.@this;

namespace PLang.Tests.App.Modules.builder;

/// <summary>Every built goal under <c>os/</c> and <c>test/</c>, walked as a build walks a goal it has steps to build in: the
/// steps that keep their code are checked against what the steps above leave. None is refused.</summary>
public class BuiltGoalWalkTests
{
    private static string RepoRoot()
    {
        var folder = System.AppContext.BaseDirectory;
        while (folder != null && !System.IO.Directory.Exists(System.IO.Path.Combine(folder, "PLang", "app")))
            folder = System.IO.Directory.GetParent(folder)?.FullName;
        return folder!;
    }

    [Test]
    public async Task NoBuiltGoalIsRefused()
    {
        var repo = RepoRoot().TrimEnd('/', '\\').Replace('\\', '/');
        var files = new[] { "os", "test" }
            .SelectMany(top => System.IO.Directory.EnumerateFiles($"{repo}/{top}", "*.pr", System.IO.SearchOption.AllDirectories))
            .Select(file => file.Replace('\\', '/'))
            .Where(file => !file.EndsWith("/app.pr") && file.Contains("/.build/"))
            .Order(StringComparer.Ordinal).ToList();

        // a system file is of os/; a test file of the nearest app above it, else test/
        string Root(string file)
        {
            if (file.StartsWith($"{repo}/os/")) return $"{repo}/os";
            var folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(file))!.Replace('\\', '/');
            while (folder != $"{repo}/test" && !System.IO.File.Exists($"{folder}/.build/app.pr"))
                folder = System.IO.Path.GetDirectoryName(folder)!.Replace('\\', '/');
            return folder;
        }

        var apps = new Dictionary<string, global::app.@this>();
        var refused = new List<string>();
        var goals = 0;
        try
        {
            foreach (var file in files)
            {
                var root = Root(file);
                if (!apps.TryGetValue(root, out var app))
                    app = apps[root] = global::PLang.Tests.Parent.App(root).Testing().Building();
                var context = app.actor.list.System.Context;
                var name = file[repo.Length..];
                var read = await ZzPath.Resolve(file[root.Length..], context).Read(context);
                if (!read.Success || await read.Value() is not ZzGoal top)
                {
                    refused.Add($"{name}: not read: {read.Error?.Message}");
                    continue;
                }

                var all = new Queue<ZzGoal>([top]);
                while (all.TryDequeue(out var goal))
                {
                    foreach (var child in goal.Child.Items()) all.Enqueue(child);
                    goals++;
                    var had = goal.Step.Items().Select(step => step.Code.Count > 0).ToList();
                    try
                    {
                        await goal.Step.Read("", context);
                        for (var i = 0; i < had.Count; i++)
                            if (had[i] && goal.Step[i].Error is { } error)
                                refused.Add($"{name} {goal.Name} [{i}] \"{goal.Step[i].Text}\": "
                                    + string.Join(" | ", (error.list ?? []).Select(cause => cause.Message)));
                    }
                    catch (Exception e) { refused.Add($"{name} {goal.Name}: {e.GetType().Name} {e.Message}"); }
                }
            }
        }
        finally
        {
            foreach (var app in apps.Values) await app.DisposeAsync();
        }

        // no goals found is a broken test, not a clean tree
        await Assert.That(goals).IsGreaterThan(500);
        // an assertion's text is cut short: every refusal is said
        if (refused.Count > 0) throw new System.Exception($"{refused.Count} refused:\n{string.Join("\n", refused)}");
    }
}
