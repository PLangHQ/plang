namespace app.module;

/// <summary>
/// Starts an app (<c>- run app '/myapp', goal=Start, name="x"</c>; <c>plang Start name=x</c>): makes the app at
/// <see cref="Path"/> as a sub app of the actor that runs it, applies the settings and variables it is given, and runs
/// its goal. The command line is this action, read from the line's arguments: the Executor makes the root app and runs
/// it as the root's.
/// </summary>
[Action("start", Cacheable = false)]
public partial class start : IContext
{
    /// <summary>The folder of the app to start: a folder on the disk.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.path.@this> Path { get; init; }

    /// <summary>The goal to run (Start when none is named) — in test mode what to test, a folder or a .test.goal.</summary>
    public partial data.@this<global::app.type.item.text.@this>? Goal { get; init; }

    /// <summary>The app's settings for this run, by their paths (<c>channel.setting.format</c>, <c>app.</c> optional),
    /// or a setting's own path with a dict of its options.</summary>
    public partial data.@this<global::app.type.item.dict.@this>? Setting { get; init; }

    /// <summary>The variables the app's user starts with (<c>name=x</c>).</summary>
    public partial data.@this<global::app.type.item.dict.@this>? Variable { get; init; }

    /// <summary>The start <paramref name="line"/> writes, for the app at <paramref name="folder"/>: its goal, its
    /// variables and its paths.</summary>
    internal start(global::app.type.item.path.@this folder, global::app.module.line.@this line, global::app.actor.context.@this context) : this(context)
    {
        Path = context.Ok(folder);
        if (line.Goal != null) Goal = context.Ok(line.Goal);
        Setting = context.Ok(line.Setting);
        Variable = context.Ok(line.Variable);
    }

    public async Task<data.@this> Start()
    {
        var made = await App();
        if (!made.Success) return made;
        await using var app = (global::app.@this)(await made.Value())!;
        var result = await app.Start(Goal is null ? null : await Goal.Value());
        return result.Copy(Context);
    }

    /// <summary>The app this start makes, a sub app of the actor that runs it, its settings and variables applied and its
    /// goal named, ready to start; or the refusal: a path the app can't be made at, or what it is given that can't be
    /// applied (the app made for it let go).</summary>
    internal async Task<data.@this> App()
    {
        global::app.@this app;
        try { app = new global::app.@this((await Path.Value())!, Context.Actor!); }
        catch (global::app.error.AppException refused) { return Context.Error(refused.Error); }
        var applied = await Apply(app);
        if (applied.Success) return Context.Ok(app);
        await app.DisposeAsync();
        return applied;
    }

    // What this start gives, applied to app: each path written on the app through the door a `set` step uses (the first
    // refused is the answer, the app let go), then its variables. A debugger a write made whose grep isn't a regex is
    // refused before the run.
    private async Task<data.@this> Apply(global::app.@this app)
    {
        var system = app.actor.list.System.Context;
        var given = Setting is null ? null : await Setting.Value();
        foreach (var name in given?.KeyNames ?? [])
        {
            var value = given!.Get(name, system)!;
            var path = name.StartsWith("app.", StringComparison.OrdinalIgnoreCase) ? name : "app." + name;
            // a bool written on a member that is an object is whether it is on (--debug is --debug.enabled=true)
            if (value.Peek() is global::app.type.item.@bool.@this && await Holds(path) is { } type
                && !typeof(global::app.type.item.@bool.@this).IsAssignableFrom(type.ClrType))
                path += ".enabled";
            var parser = new global::app.type.item.variable.parser.@this($"%!{path}%", app.type.list);
            if (parser.Whole is not { } variable) return system.Error(parser.Error[0]);
            var set = await variable.Set(value, system);
            // a write the path refuses is the line's refusal: it names what the line said, the path's reason its cause
            if (!set.Success)
                return system.Error(new global::app.error.@this(
                    $"'--{name}={value.Peek()}' can't be written: {set.Error!.Message}", "ArgumentRefused", 400) { list = [set.Error!] });
        }

        var user = app.actor.list.User.Context;
        if (Variable is not null && await Variable.Value() is { } variables)
            foreach (var entry in variables.Entries(user)) await user.Variable.Set(entry.Name, entry);

        if (app.debug is { Enabled.Value: true } debug && await debug.Grep(system) is { Success: false } refused) return refused;
        return system.Ok();

        // the type of the member path names, as its owner lists it; null when its owner can't be read or lists none
        async Task<global::app.type.@this?> Holds(string path)
        {
            var dot = path.LastIndexOf('.');
            var owner = new global::app.type.item.variable.parser.@this($"%!{path[..dot]}%", app.type.list);
            if (owner.Whole is not { } variable || await variable.Start(system) is not { Success: true } read
                || read.Peek() is not { IsNull: false } item) return null;
            var key = path[(dot + 1)..];
            return app.type.list.Member(item.GetType())
                .FirstOrDefault(member => string.Equals(member.Name, key, StringComparison.OrdinalIgnoreCase))?.Type;
        }
    }

}
