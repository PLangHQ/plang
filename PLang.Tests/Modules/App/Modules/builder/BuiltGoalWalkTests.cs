using Built = app.goal.@this;
using Filed = app.type.item.path.@this;

namespace PLang.Tests.App.Modules.builder;

/// <summary>Every built goal under <c>os/</c> and <c>test/</c>, walked as a build walks a goal it has steps to build in:
/// the steps that keep their code are checked against what the steps above leave, and each saved action against today's
/// catalogue. None is refused (schema 220). No key,
/// no network, and it writes nothing. A goal whose <c>.pr</c> is older than its <c>.goal</c> can be red until it is built.</summary>
public class BuiltGoalWalkTests
{
    // the top folders whose built files aren't the runtime's and the tests': what's held for them or by them
    private static readonly string[] Apart = [".git", ".bot", ".build", "PLang.Tests", "Publish", "TestBuild", "docs", "scratch"];

    // where a run of a plang test copies its app: what is left there isn't the repo's, and git doesn't see it
    private const string Running = "/test/plan/db/module/db/setup/astepaddedbetween/running/";

    private static string RepoRoot()
    {
        var folder = System.AppContext.BaseDirectory;
        while (folder != null && !System.IO.Directory.Exists(System.IO.Path.Combine(folder, "PLang", "app")))
            folder = System.IO.Directory.GetParent(folder)?.FullName;
        return folder!.Replace('\\', '/').TrimEnd('/');
    }

    // the repo's built goals, wherever they are
    private static List<string> OnDisk(string repo)
        => System.IO.Directory.EnumerateDirectories(repo)
            .Where(top => !Apart.Contains(System.IO.Path.GetFileName(top)))
            .SelectMany(top => System.IO.Directory.EnumerateFiles(top, "*.pr", System.IO.SearchOption.AllDirectories))
            .Select(file => file.Replace('\\', '/'))
            .Where(file => !file.EndsWith("/app.pr") && !file.Contains("/bin/") && !file.Contains("/obj/") && !file.Contains(Running))
            .Order(StringComparer.Ordinal).ToList();

    [Test]
    public async Task NoBuiltGoalIsRefused()
    {
        var repo = RepoRoot();

        // a system file is of os/; a test file of the nearest app above it, else test/
        string Root(string file)
        {
            if (file.StartsWith($"{repo}/os/")) return $"{repo}/os";
            var folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(file))!.Replace('\\', '/');
            while (folder != $"{repo}/test" && !System.IO.File.Exists($"{folder}/.build/app.pr"))
                folder = System.IO.Path.GetDirectoryName(folder)!.Replace('\\', '/');
            return folder;
        }

        var files = OnDisk(repo);
        var walked = files.Where(file => file.StartsWith($"{repo}/os/") || file.StartsWith($"{repo}/test/")).ToList();
        var apps = new Dictionary<string, global::app.@this>();
        var refused = new List<string>();
        // every built file the repo has is walked, so a folder that moves doesn't leave it green on half of them
        refused.AddRange(files.Except(walked).Select(file => $"{file[repo.Length..]}: built, and not walked"));
        var read = 0;
        try
        {
            foreach (var file in walked)
            {
                var root = Root(file);
                if (!apps.TryGetValue(root, out var app))
                    app = apps[root] = global::PLang.Tests.Parent.App(root).Testing().Building();
                var context = app.actor.list.System.Context;
                var name = file[repo.Length..];
                var content = await Filed.Resolve(file[root.Length..], context).Read(context);
                if (!content.Success || await content.Value() is not Built top)
                {
                    refused.Add($"{name}: not read: {content.Error?.Message}");
                    continue;
                }
                read++;
                // a build has every goal it builds before it goes through one: Setup's steps are checked at their place in it
                app.build!.Setup.Add(top);

                // and its saved code against today's catalogue: an option or an action that went is named the day it goes
                if (await top.Invalid(context) is { } stale) refused.Add($"{name}: stale: {stale.Message}");

                var all = new Queue<Built>([top]);
                while (all.TryDequeue(out var goal))
                {
                    foreach (var child in goal.Child.Items()) all.Enqueue(child);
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

        // an assertion's text is cut short: every refusal is said
        if (refused.Count > 0) throw new System.Exception($"{refused.Count} refused:\n{string.Join("\n", refused)}");

        // as many read as there are on disk, and no goals found is a broken test, not a clean tree
        await Assert.That(files.Count).IsGreaterThan(0);
        await Assert.That(read).IsEqualTo(files.Count);
    }
}
