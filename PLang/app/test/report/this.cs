using app.error;

namespace app.test.report;

/// <summary>
/// What a test run comes to — when it started, what it covered, how many tests ended how, and whether it
/// passed. Reads the run's tests off the list it was born with; <c>test.report</c> writes it out.
/// </summary>
public sealed class @this
{
    private readonly global::app.test.list.@this _tests;

    /// <summary>The report of <paramref name="tests"/>, its start born holding the app's datetime type from
    /// <paramref name="types"/>.</summary>
    public @this(global::app.test.list.@this tests, global::app.type.list.@this types)
    {
        _tests = tests;
        StartedAt = new(System.DateTime.UtcNow, types[typeof(global::app.type.item.datetime.@this)]);
    }

    /// <summary>When the run started.</summary>
    public global::app.type.item.datetime.@this StartedAt { get; }

    /// <summary>The run's coverage. Each test's App records its own, then merges it in here.</summary>
    public Coverage Coverage { get; } = new();

    // The folders the run's tests weren't looked for in, each once. The lock is this list's.
    private readonly List<global::app.type.item.path.@this> _skipped = [];

    /// <summary>Takes in the folders a finding of tests didn't go into (a link, one that can't be read): the run says
    /// so.</summary>
    internal void Skip(IEnumerable<global::app.type.item.path.@this> folders)
    {
        lock (_skipped) _skipped.AddRange(folders.Where(folder => !_skipped.Contains(folder)).ToList());
    }

    /// <summary>Per-status counts across the run's tests. Every status key is present, even with count 0.</summary>
    public Dictionary<Status, int> Summary()
    {
        var summary = new Dictionary<Status, int>();
        foreach (Status status in System.Enum.GetValues<Status>())
            summary[status] = 0;
        foreach (var test in _tests.Items())
            summary[test.Status]++;
        return summary;
    }

    /// <summary>
    /// Writes the run out: to the console its summary, the folders not looked in, each test (a failure with why) and the coverage —
    /// unless the run is nested in a test, whose verdict it is — and the artefact at the app root, in the
    /// format test's setting says. The json artefact is the tests' own wire form. Answers the tests, the artefact's facts on its Properties
    /// (format, reportPath, content, the summary counts); a top-level run that didn't pass answers its
    /// verdict — after the artefact is written.
    /// </summary>
    public async Task<global::app.data.@this> Write(global::app.actor.context.@this context)
    {
        var tests = _tests.Items().ToList();
        var chosen = (await context.Setting.Get<global::app.test.setting.@this>()).Format.Value;
        var nested = global::app.test.@this.Current(context) != null;
        var summary = Summary();
        List<global::app.type.item.path.@this> skipped;
        lock (_skipped) skipped = [.. _skipped];

        if (!nested)
        {
            var console = new System.Text.StringBuilder();
            console.AppendLine($"Test summary: {tests.Count} total, "
                + $"{summary[Status.Pass]} pass, {summary[Status.Fail]} fail, "
                + $"{summary[Status.Timeout]} timeout, {summary[Status.Stale]} stale, "
                + $"{summary[Status.Skipped]} skipped");
            foreach (var folder in skipped)
                console.AppendLine($"  [NotLookedIn] {folder} — it can't be read, isn't allowed, or is a link that leads back to a folder it is in: no test in it is run");
            var version = _tests.App.Version;
            foreach (var test in tests)
            {
                var drift = !string.IsNullOrEmpty(test.Goal.BuilderVersion) && !string.IsNullOrEmpty(version)
                    && !string.Equals(test.Goal.BuilderVersion, version, System.StringComparison.Ordinal);
                console.AppendLine($"  [{test.Status}] {test.Goal.Path} ({test.Duration.Value.TotalMilliseconds:F0}ms)"
                    + (drift ? " [builder drift]" : ""));
                await test.Explain(console, context);
            }
            // the app's own goals under test — each file's public goal and its private ones; test files test them
            var goals = new List<global::app.goal.@this>();
            await foreach (var file in context.App.goal.list.Walk(new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)]).Set("os", false), context))
                if (!file.IsTest) goals.AddRange([file, .. file.Child.Items()]);
            foreach (var folder in context.App.goal.list.Skipped.Except(skipped))
                console.AppendLine($"  [NotLookedIn] {folder} — it can't be read, isn't allowed, or is a link that leads back to a folder it is in: no goal in it is in the coverage");
            console.Append(Coverage.Text(context.App.module, goals));
            // the channel ends the line
            await context.Actor.Channel[global::app.channel.list.@this.Output].WriteText(console.ToString().TrimEnd('\r', '\n'));
        }

        // the run written by the chosen format's kind, its Out face, to the file that kind writes a report to
        var run = new global::app.type.item.list.@this<global::app.test.@this>(tests,
            context.App.type.list[typeof(global::app.type.item.list.@this<global::app.test.@this>)]);
        using var ms = new System.IO.MemoryStream();
        var encoded = await chosen.Kind.Encode(ms, context.Ok(run), context, global::app.View.Out);
        if (!encoded.Success) return encoded;
        var content = System.Text.Encoding.UTF8.GetString(ms.ToArray());
        var target = global::app.type.item.path.@this.Resolve("/.test/" + chosen.Kind.Report, context);
        var path = await target.WriteText(content, context);
        if (!path.Success) return context.Error(path.Error!);

        var result = context.Ok<global::app.type.item.list.@this<global::app.test.@this>>(run);
        result.Properties.Set("format", chosen.ToString());
        result.Properties.Set("reportPath", target.Absolute);
        result.Properties.Set("content", content);
        result.Properties.Set("summaryTotal", tests.Count);
        result.Properties.Set("summaryPass", summary[Status.Pass]);
        result.Properties.Set("summaryFail", summary[Status.Fail]);
        result.Properties.Set("variableSnapshotCount", tests.Count(t => t.Error?.Variables is { CountRaw: > 0 }));

        if (!nested && Verdict() is { } failed) return context.Error(failed);
        return result;
    }

    /// <summary>Why this run did not pass, or null when it did — tests ran and each passed or was
    /// deliberately skipped. It fails when nothing was discovered, when a test could not load (grouped
    /// by reason: "12 tests could not load: old .pr format … — rebuild it."), when a test never ran,
    /// and when a test failed or timed out.</summary>
    public Error? Verdict()
    {
        var tests = _tests.Items().ToList();
        if (tests.Count == 0)
            return new Error("no tests were discovered — nothing ran.", "NoTestsDiscovered", 400);

        static string Counted(int count) => count == 1 ? "1 test" : $"{count} tests";
        var problems = new List<string>();
        var stale = tests.Where(t => t.Status == Status.Stale).ToList();
        foreach (var group in stale.GroupBy(t => t.StatusReason?.ToString() ?? "unknown reason"))
            problems.Add($"{Counted(group.Count())} could not load: {group.Key.TrimEnd('.')}");
        if (tests.Count(t => t.Status == Status.Ready) is > 0 and var idle)
            problems.Add($"{Counted(idle)} did not run");
        if (tests.Count(t => t.Status is Status.Fail or Status.Timeout) is > 0 and var failed)
            problems.Add($"{Counted(failed)} failed");

        // each test that could not load says why, whole, as a cause
        return problems.Count == 0 ? null
            : new Error(string.Join("; ", problems) + ".", "TestRunFailed", 400)
            {
                list = stale.Where(t => t.Error != null).Select(t => t.Error!).ToList(),
            };
    }
}
