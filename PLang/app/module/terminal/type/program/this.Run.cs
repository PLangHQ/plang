using System.Diagnostics;
using System.Text;
using app.error;
using Call = app.goal.step.action.@this;
using Context = app.actor.context.@this;
using Text = app.type.item.text.@this;

namespace app.module.terminal.type.program;

public sealed partial class @this
{
    // ---- start: run to the end ----------------------------------------------------------------

    /// <summary>Runs it to its end — <c>terminal.start</c>: the value is its stdout; its exit code, stderr, duration,
    /// file and whether the timeout stopped it ride beside. Interactive, it takes this console until it exits;
    /// as administrator (Windows, UAC), only its exit code comes back.</summary>
    internal async Task<global::app.data.@this<Text>> Run(start step)
    {
        var context = asked.Context;
        if (await Prepare() is { } failed) return global::app.data.@this<Text>.From(failed);
        var timeout = Setting.TimeoutInSec.ToDouble();
        using var cts = timeout > 0 ? new CancellationTokenSource(TimeSpan.FromSeconds(timeout)) : new CancellationTokenSource();

        if ((await step.Administrator.Value())!.Value)
        {
            if (Sandbox != null)
                return global::app.data.@this<Text>.From(context.Error(new ActionError("A program started as administrator can't be held to permissions.", "PermissionNotEnforced", 400)));
            // Windows starts it through UAC, which passes none of these: a step that gives one is told, not ignored
            var given = new (string Name, global::app.data.@this? Option)[] { (nameof(step.Input), step.Input), (nameof(step.OnOutput), step.OnOutput),
                (nameof(step.OnError), step.OnError), (nameof(step.Environment), step.Environment) }
                .Where(each => each.Option is { IsInitialized: true, HasValue: true }).Select(each => each.Name).ToList();
            if (given.Count > 0)
                return global::app.data.@this<Text>.From(context.Error(new ActionError(
                    $"A program started as administrator gets no {string.Join(", ", given)}: Windows starts it through UAC, which passes none of them, and only its exit code comes back.",
                    "AdministratorNotSupported", 400)));
            return await Elevated(context, cts.Token);
        }
        if ((await step.Interactive.Value())!.Value) return await Attached(context, cts.Token);
        return await Captured(step, context, cts.Token);
    }

    // It owns this console until it exits: keyboard in, screen out. Nothing is captured.
    private async Task<global::app.data.@this<Text>> Attached(Context context, CancellationToken ct)
    {
        Info!.UseShellExecute = false;
        var watch = Stopwatch.StartNew();
        var started = await asked.Terminal.Start(this, context);
        if (!started.Success) return global::app.data.@this<Text>.From(started);
        using var os = (await started.Value())!.Take();
        var stopped = await Waited(os, ct);
        return Result(context, "", "", stopped ? -1 : os.ExitCode, watch.Elapsed, stopped);
    }

    // Windows elevation goes through the shell (UAC); the shell can't hand back its streams, so only the exit code
    // returns. Environment variables don't pass through runas.
    private async Task<global::app.data.@this<Text>> Elevated(Context context, CancellationToken ct)
    {
        if (!OperatingSystem.IsWindows())
            return global::app.data.@this<Text>.From(context.Error(new ActionError("Starting a program as administrator is supported on Windows only.", "NotSupported", 400)));
        var elevated = new ProcessStartInfo(Info!.FileName) { UseShellExecute = true, Verb = "runas", WorkingDirectory = Info.WorkingDirectory };
        foreach (var parameter in Info.ArgumentList) elevated.ArgumentList.Add(parameter);
        Info = elevated;
        var watch = Stopwatch.StartNew();
        var started = await asked.Terminal.Start(this, context);
        if (!started.Success) return global::app.data.@this<Text>.From(started);
        using var os = (await started.Value())!.Take();
        var stopped = await Waited(os, ct);
        return Result(context, "", "", stopped ? -1 : os.ExitCode, watch.Elapsed, stopped);
    }

    // Output and error are read line by line. Both streams feed one queue, so the OnOutput and OnError goals run one at
    // a time, in arrival order, on this flow — never two at once. They run inside this step, so they don't take the
    // app's callback gate (a callback holding it could be the one running this step).
    private async Task<global::app.data.@this<Text>> Captured(start step, Context context, CancellationToken ct)
    {
        Redirect();
        // the input as text, written by the value itself — a text its characters, a dict or list its json; what Input
        // names, as it is (a dict stays a dict) — not first made into text, which would lose it
        string? input = null;
        if (step.Input is { IsInitialized: true, HasValue: true })
        {
            // judged as the step wrote it: a secret it names goes to the program, one inside something bigger stops
            global::app.data.@this judged;
            global::app.View view;
            global::app.type.item.@this? given;
            try
            {
                (judged, view) = await global::app.View.Send.Judge(new global::app.data.@this("input", step.Input.Peek(), context: context), context);
                given = await judged.Value();
                if (!judged.Success || judged.Exits) return global::app.data.@this<Text>.From(judged);
                // one that holds nothing is its setting, which a start trusted by its origin takes none of
                if (given.IsNull) given = Trusted ? null : await step.Input.Value();
            }
            catch (global::app.error.AppException ex) { return global::app.data.@this<Text>.From(context.Error(ex.Error)); }
            if (given is Text t) input = t.Clr<string>();
            else if (given != null)
            {
                using var stream = new MemoryStream();
                var written = await Text.Encode(stream, context.Ok(given), context, view, null, CancellationToken.None);
                if (!written.Success) return global::app.data.@this<Text>.From(written);
                input = Encoding.UTF8.GetString(stream.ToArray());
            }
        }
        var onOutput = await step.OnOutput.Value();
        var onError = await step.OnError.Value();
        var echo = Setting.Echo.Value;
        var max = (int)Math.Min(Setting.MaxOutputSize.ToDouble(), int.MaxValue);

        var watch = Stopwatch.StartNew();
        var started = await asked.Terminal.Start(this, context);
        if (!started.Success) return global::app.data.@this<Text>.From(started);
        var running = (await started.Value())!;
        var lines = running.Lines();
        var stdin = running.input;
        using var os = running.Take();
        // written while its output is read: more than a pipe holds, written first, would have both wait on each other
        var writing = Task.Run(async () =>
        {
            try { if (input != null) await stdin.Write(context.Ok((Text)input)); }
            finally { stdin.Close(); }
        });

        var output = new StringBuilder();
        var error = new StringBuilder();
        var stopped = false;
        try
        {
            await foreach (var (isError, line) in lines.ReadAllAsync(ct))
            {
                var text = isError ? error : output;
                if (text.Length < max) text.AppendLine(line);
                if (echo) await context.Actor.Channel[isError ? global::app.channel.list.@this.Error : global::app.channel.list.@this.Output].WriteText(line);
                var call = isError ? onError : onOutput;
                if (call != null) await OnLine(call, line, context);
            }
            await os.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            stopped = true;
            os.Kill();
        }
        // what it didn't read of its input is no error of the run (it may end before reading it all)
        try { await writing; }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
        return Result(context, output.ToString().TrimEnd('\r', '\n'), error.ToString().TrimEnd('\r', '\n'),
            stopped ? -1 : os.ExitCode, watch.Elapsed, stopped);
    }

    // ---- open: keep running --------------------------------------------------------------------

    /// <summary>Starts it and returns at once with it running — <c>terminal.open</c>: its lines go to OnOutput and
    /// OnError as they come; binary, or going to a screen, its stdout is messages.</summary>
    internal async Task<global::app.data.@this<process.@this>> Open(open step)
    {
        var context = asked.Context;
        // read before the program starts: one that can't be read leaves none running with no handle to it
        var onOutput = await step.OnOutput.Value();
        var onError = await step.OnError.Value();
        var screen = await step.OutputTo.Value();
        var isBinary = (await step.Binary.Value())!.Value;
        Pipe = (await step.Pipe.Value())!.Value;
        if (await Prepare() is { } failed) return global::app.data.@this<process.@this>.From(failed);
        Redirect();
        if (Pipe && !OperatingSystem.IsLinux())
            return global::app.data.@this<process.@this>.From(context.Error(new ActionError("A program gets a pipe pair on Linux only.", "NotSupported", 400)));

        var started = await asked.Terminal.Start(this, context);
        if (!started.Success) return started;
        var running = (await started.Value())!;
        // binary messages when asked — or when the output goes to a screen, which takes nothing else
        if (isBinary || screen != null) running.ReadMessages(onOutput, onError, screen, context);
        else running.Read(onOutput, onError, context);
        return context.Ok<process.@this>(running);
    }

    // ---- shared ------------------------------------------------------------------------------

    // True when the timeout stopped it.
    private static async Task<bool> Waited(code.child.@this os, CancellationToken ct)
    {
        try { await os.WaitForExitAsync(ct); return false; }
        catch (OperationCanceledException)
        {
            os.Kill();
            return true;
        }
    }

    /// <summary>Runs the held goal call once for one line, the line as <c>%!data%</c>. A failing call is reported on
    /// the error channel and the program keeps running.</summary>
    private static async Task OnLine(Call call, string line, Context context)
    {
        global::app.data.@this result;
        await using (context.call.Push([process.@this.Written(line, context)], await context.call.Setting(), call))
            result = await call.Start(context);
        if (!result.Success) await context.Actor.Channel.Report(result);
    }

    private global::app.data.@this<Text> Result(Context context, string output, string error, int exitCode, TimeSpan duration, bool stopped)
    {
        var result = context.Ok<Text>(output, context.App.type.list["text"]);
        result.Properties["ExitCode"] = exitCode;
        result.Properties["Error"] = error;
        result.Properties["Duration"] = duration.TotalSeconds;
        result.Properties["Program"] = File!.Written.Absolute;
        result.Properties["TimedOut"] = stopped;
        return result;
    }
}
