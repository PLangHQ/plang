using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using app.Attributes;
using Force.DeepCloner;

namespace app.module.build;

/// <summary>
/// The app's build — <c>%!app.build%</c>: null on a run; there when the run builds (<c>plang build</c>, or any of its
/// settings written), its setting at <c>%!app.build.setting%</c>. It holds no context: what it needs it reads through
/// its asker's. A build made for another holder is a new one.
/// </summary>
public sealed partial class @this : global::app.type.item.@this, global::app.type.item.setting.ISetting<setting.@this>
{
    // .pr writes go through goal.Output (Store view) via the channel serializer; [Store] filtering
    // lives in the Output path (Tagged.PropertiesFor selects [Store] for View.Store; goal/step/action
    // write their own forms, the rest through item's tagged walk).

    /// <summary>Born holding its type, empty: no files over the disk yet.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A new build: what one holds in memory is its own app's alone.</summary>
    public override global::app.type.item.@this Copy() => new @this(Type);

    /// <summary>Whether the app builds: made means wanted, so on until a write turns it off
    /// (<c>--build.enabled=false</c>).</summary>
    [global::app.LlmBuilder, Out] public global::app.type.item.@bool.@this Enabled { get; set; } = true;

    /// <summary>The files the build checks its goals over, for the whole build: the disk of the asker's app, with what
    /// the goals' steps write, move and delete held in memory — a file one step saves is there for the step that reads
    /// it, and nothing reaches the disk. Made at the first ask, the first made kept. A test adds a mock with
    /// <c>Files(context).Add</c>.</summary>
    public global::app.type.item.path.file.filesystem.overlay.@this Files(actor.context.@this context)
        => _files ?? System.Threading.Interlocked.CompareExchange(ref _files, new(context.App.filesystem), null) ?? _files;
    private global::app.type.item.path.file.filesystem.overlay.@this? _files;

    /// <summary>The Setups of the goals it builds.</summary>
    internal setup.@this Setup { get; } = new();

    /// <summary>
    /// Build-mode bootstrap, for the app of <paramref name="context"/>. Confirms the app should be created (interactive
    /// y/n prompt) when no <c>.build/app.pr</c> exists and <c>--app.setting.create=true</c> wasn't passed; switches to
    /// the User actor; dispatches the system Build goal. Headless / CI-redirected stdin returns NoAppFound rather than
    /// blocking on a prompt nobody can answer.
    /// </summary>
    public async Task<data.@this> Start(actor.context.@this context)
    {
        var appPrPath = global::app.type.item.path.@this.Resolve("/.build/app.pr", context.App.actor.list.System.Context!);
        var appPrExists = await appPrPath.Exists(context.App.actor.list.System.Context!);
        // No app marker on disk → confirm creation (or error when headless).
        if ((!appPrExists.Success || (await appPrExists.Value())?.Value != true) && !(await context.Setting.Get<global::app.setting.@this>()).Create.Value)
        {
            if (Console.IsInputRedirected)
                return context.Error(new global::app.error.ServiceError(
                    $"No app found at {context.App.filesystem.root.Absolute}. Run plang build from your app's root directory, or use --app.setting.create=true.", "NoAppFound", 400));

            // Creating the app writes it at its root: the User actor's consent, asked through the one consent door
            // (of the actor's own input); a no, or no answer, is the denial.
            var userContext = context.App.actor.list.User.Context;
            var asker = userContext.Actor!;
            var root = context.App.filesystem.root;
            var consent = await asker.Permission.Ask(new global::app.type.item.text.@this(
                $"No app found at {root.Absolute}. Create new app? (y/n)", context.App.type.list[typeof(global::app.type.item.text.@this)]), userContext);
            if (!consent.Success) return consent;
        }

        // The builder runs under the User actor's context — user code output/channels resolve through it; no
        // global "current actor" switch needed. Building the runtime's own os folder rebuilds the goals only the
        // system may write, so that build runs as the system — chosen here, at the build's start, never by a
        // program. Its goal loads through the goal collection, which registers what it loads.
        var app = context.App;
        var isOs = app.filesystem.root.Equals(app.filesystem.os);
        var builder = (isOs ? app.actor.list.System : app.actor.list.User).Context;
        var loaded = await app.goal.Load("/system/builder/Build.goal");
        if (!loaded.Success) return loaded;
        return await ((await loaded.Value()) as global::app.goal.@this)!.Start(builder);
    }
}
