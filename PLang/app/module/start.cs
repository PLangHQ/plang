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
        if (line.Goal != null) Goal = context.Ok(new global::app.type.item.text.@this(line.Goal, context.App.type.list[typeof(global::app.type.item.text.@this)]));
        Setting = context.Ok(line.Setting(context));
        Variable = context.Ok(line.Variable(context));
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
            if (await Write(name, given!.Get(name, system)!) is { Success: false } line) return line;

        // a test run runs its tests, never a goal: what's tested is said to its list, as every word on the line maps to
        // the app
        if (Goal is not null && await Goal.Value() is { } word && word.ToString().Length > 0 && app.test is { Enabled.Value: true })
            return system.Error(new global::app.error.@this(
                $"a test run runs no goal ('{word}'): name what's tested to its list, --test.list={word}", "ArgumentRefused", 400));

        var user = app.actor.list.User.Context;
        if (Variable is not null && await Variable.Value() is { } variables)
            foreach (var entry in variables.Entries(user)) await user.Variable.Set(entry.Name, entry);

        if (app.debug is { Enabled.Value: true } debug && await debug.Grep(system) is { Success: false } refused) return refused;
        return system.Ok();

        // One path the line gives, written on the app through the set door. A bool on a member that is an object is
        // whether it is on (--debug is --debug.enabled=true); a dict on one is its members, each written as its own path
        // (--test={"list":…} is --test.list=…) — a setting, a dict, takes it whole.
        async Task<data.@this> Write(string name, data.@this value)
        {
            var path = name.StartsWith("app.", StringComparison.OrdinalIgnoreCase) ? name : "app." + name;
            var named = await Names(path);
            if (!named.Success) return named;
            var type = named.Peek() as global::app.type.@this;
            if (value.Peek() is global::app.type.item.dict.@this members && type?.ClrType is { } clr
                && !typeof(global::app.type.item.dict.@this).IsAssignableFrom(clr)
                && !typeof(global::app.type.item.setting.@this).IsAssignableFrom(clr))
            {
                foreach (var key in members.KeyNames)
                    if (await Write($"{name}.{key}", members.Get(key, system)!) is { Success: false } member) return member;
                return system.Ok();
            }
            if (value.Peek() is global::app.type.item.@bool.@this && type is not null
                && !typeof(global::app.type.item.@bool.@this).IsAssignableFrom(type.ClrType))
                path += ".enabled";
            // a plain value on a member that holds settings is one of its settings', and says which
            else if (value.Peek() is { IsNull: false } plain && type?.ClrType is { } holder && !holder.IsInstanceOfType(plain)
                     && app.type.list.Member(holder)["setting"]?.Type is { ClrType: { } settings } held)
                return system.Error(new global::app.error.@this(
                    $"'--{name}={plain}' can't be written: {path.Split('.')[^1]} holds settings, write one of them: --{path["app.".Length..]}.setting.<option>=… "
                    + $"({string.Join(", ", held.Facts(settings).Options.Select(option => option.Name.ToLowerInvariant()))})",
                    "ArgumentRefused", 400));
            var parser = new global::app.type.item.variable.parser.@this($"%!{path}%", app.type.list);
            if (parser.Whole is not { } variable) return system.Error(parser.Error[0]);
            var set = await variable.Set(value, system);
            if (set.Success) return system.Ok();
            // a last name its owner has no place for (an owner the write made, so its names couldn't be read before) names
            // nothing, as Names says it, by its plang path
            if (set.Error is { Key: "CannotSetChild" or "NoAddedMember" })
                return Unknown(path, path.Split('.').Length - 1);
            // a write the path refuses is the line's refusal: it names what the line said, the path's reason its cause
            return system.Error(new global::app.error.@this(
                $"'--{name}={value.Peek()}' can't be written: {set.Error!.Message}", "ArgumentRefused", 400) { list = [set.Error!] });
        }

        // A name on the line that its owner has no member for: the command line sets what exists.
        data.@this Unknown(string path, int at)
        {
            var names = path.Split('.');
            return system.Error(new global::app.error.@this(
                $"'--{string.Join('.', names[1..])}' names nothing on the app: '{names[at]}' is no member of {string.Join('.', names[..at])}. The command line sets what exists.",
                "UnknownSetting", 400));
        }

        // What path names, read step by step from the app: the line configures what exists, so a name that holds nothing,
        // that its owner doesn't list, on an owner a write would add it to (a property owner, the app) is refused — a `set`
        // step's add is not the line's. Past a name that holds nothing (a member a write makes, a setting's option) the
        // write's own door answers. Else the type of the member the path ends on, as its owner lists it (nothing when it
        // lists none).
        async Task<data.@this> Names(string path)
        {
            var names = path.Split('.');
            global::app.type.item.@this owner = app;
            for (var at = 1; at < names.Length; at++)
            {
                var listed = app.type.list.Member(owner.GetType())
                    .FirstOrDefault(member => string.Equals(member.Name, names[at], StringComparison.OrdinalIgnoreCase));
                if (at == names.Length - 1 && listed is not null) return system.Ok(listed.Type);
                // a name before the last is read for the owner of the next; the last is what's written, never read
                var read = at == names.Length - 1 ? null
                    : new global::app.type.item.variable.parser.@this($"%!{string.Join('.', names[..(at + 1)])}%", app.type.list);
                if (read?.Whole is { } variable && await variable.Start(system) is { Success: true } held
                    && held.Peek() is global::app.type.item.@this { IsNull: false } item)
                {
                    owner = item;
                    continue;
                }
                if (listed is null && owner is global::app.type.item.property.IOwner) return Unknown(path, at);
                return system.Ok();
            }
            return system.Ok();
        }
    }

}
