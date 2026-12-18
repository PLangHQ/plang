using System.Text.Json;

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

    /// <summary>The modes it runs in, each on or off: <c>debug</c>, <c>test</c>, <c>build</c>. A mode is on too when a
    /// setting of its is given.</summary>
    public partial data.@this<global::app.type.item.dict.@this>? Mode { get; init; }

    /// <summary>The start a command line writes, for the app at <paramref name="folder"/>: the one argument that is no
    /// property is the goal (<c>build</c> first is the build mode); a <c>--</c> property is a setting's path or a mode
    /// word; any other is a variable. Values are JSON (text when they aren't). A line it can't read — a second goal, a
    /// setting's path written as the goal, a mode word given a value, one property written twice in different case — is
    /// an AppException carrying ArgumentRefused, naming the argument and the form that says what was meant.</summary>
    internal start(global::app.type.item.path.@this folder, string[] args, global::app.actor.context.@this context) : this(context)
    {
        if (args.Length > 0 && args[0].Equals("build", StringComparison.OrdinalIgnoreCase)) args = ["--build", .. args[1..]];
        var types = context.App.type.list;
        var dict = types[typeof(global::app.type.item.dict.@this)];
        var json = types["item"].kind["json"]!;
        var store = context.Actor!.Setting;

        // a value as json reads it (a number, a bool, null, an object, a list); null when it is no json
        global::app.type.item.@this? Json(string raw)
        {
            if (raw.Length == 0) return null;
            try { return json.Parse(raw, context); }
            catch (JsonException) { return null; }
        }

        // a value as written: json, an object or a list running on over the arguments after it until it is whole;
        // else text, its shell quotes off
        global::app.type.item.@this Value(string raw, ref int at)
        {
            if (raw.StartsWith('{') || raw.StartsWith('['))
                for (var text = raw; ; text += " " + args[++at])
                {
                    if (Json(text) is { } whole) return whole;
                    if (at + 1 >= args.Length) return new global::app.type.item.text.@this(text, types[typeof(global::app.type.item.text.@this)]);
                }
            if (raw.Length > 1 && ((raw[0] == '"' && raw[^1] == '"') || (raw[0] == '\'' && raw[^1] == '\''))) raw = raw[1..^1];
            return Json(raw) ?? new global::app.type.item.text.@this(raw, types[typeof(global::app.type.item.text.@this)]);
        }

        // a mode word's value: on or off. A dict is its settings written at the wrong path; any other value it would drop.
        bool Word(string name, global::app.type.item.@this value, global::app.type.item.setting.IMode mode)
        {
            if (value is global::app.type.item.dict.@this)
                throw new global::app.error.AppException(new global::app.error.@this(
                    $"'--{name}' takes no settings: write them at its setting's path, --{store.Address(mode.GetType())}={{…}} or --{store.Address(mode.GetType(), "<option>")}=value.",
                    "UnknownSetting", 400));
            if (value is not global::app.type.item.@bool.@this on)
                throw new global::app.error.AppException(Refused(
                    $"'--{name}={value}' gives --{name} a value it takes none of: it is on (--{name}) or off (--{name}=false). " + mode.Meant(value, store)));
            return on.Value;
        }

        var (setting, variable, mode) = (new global::app.type.item.dict.@this(dict), new global::app.type.item.dict.@this(dict), new global::app.type.item.dict.@this(dict));
        // each property's name as first written, by its name in any case: one written again in another case is refused
        var written = new Dictionary<(string Name, bool IsFlag), string>(new Key());
        string? goal = null;
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!IsProperty(arg))
            {
                if (goal != null)
                    throw new global::app.error.AppException(Refused($"'{arg}' is a second goal: the line names one goal, '{goal}'. A value is {arg}=…, a setting --{arg}=…."));
                if (IsSettingPath(arg))
                    throw new global::app.error.AppException(Refused($"'{arg}' is no goal: a setting is written --{arg}=…, a value {arg}=…."));
                goal = arg;
                continue;
            }
            var flag = arg.StartsWith("--");
            if (flag) arg = arg[2..];
            var equals = arg.IndexOf('=');
            var name = equals < 0 ? arg : arg[..equals];
            // a bare flag (--build) is true
            var value = equals < 0
                ? new global::app.type.item.@bool.@this(true, types[typeof(global::app.type.item.@bool.@this)])
                : Value(arg[(equals + 1)..], ref i);
            if (written.TryGetValue((name, flag), out var before) && !string.Equals(before, name, StringComparison.Ordinal))
            {
                var dashes = flag ? "--" : "";
                throw new global::app.error.AppException(Refused(
                    $"'{dashes}{before}' and '{dashes}{name}' are one {(flag ? "setting" : "value")} written twice in different case: write it once."));
            }
            written[(name, flag)] = name;
            if (!flag) variable.Set(name, value);
            else if (store.Mode(name) is { } word) mode.Set(word.Word, Word(name, value, word));
            else setting.Set(name, value);
        }
        Path = context.Ok(folder);
        if (goal != null) Goal = context.Ok(new global::app.type.item.text.@this(goal, types[typeof(global::app.type.item.text.@this)]));
        Setting = context.Ok(setting);
        Variable = context.Ok(variable);
        Mode = context.Ok(mode);
    }

    public async Task<data.@this> Start()
    {
        var made = await App();
        if (!made.Success) return made;
        await using var app = (global::app.@this)(await made.Value())!;
        var result = await app.Start();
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

    // What this start gives, applied to app: its settings checked and written (all or none), its modes, its variables,
    // the goal it runs.
    private async Task<data.@this> Apply(global::app.@this app)
    {
        var system = app.actor.list.System;
        var store = system.Setting;
        var set = await Values(store, system.Context);
        if (!set.Success) return set;
        var values = (await set.Value())!;
        foreach (var entry in values.Entries(system.Context)) store.Set(entry.Name, entry);

        var mode = Mode is null ? null : await Mode.Value();
        // a mode is on when its word is given (and not false), or when the run writes its setting
        bool? Word(string name) => mode?.Has(name) == true ? mode.Get(name, system.Context)!.ToBoolean() : null;
        string? Written(string name) => store.Mode(name)?.GetType() is { } setting
            ? values.KeyNames.FirstOrDefault(address => store.Of(address) == setting) : null;
        bool On(string name) => Word(name) == true || Written(name) != null;
        // a mode turned off while the line writes its setting says two things: the run's answer, naming both
        foreach (var name in mode?.KeyNames ?? [])
            if (Word(name) == false && Written(name) is { } address)
                return system.Context.Error(Refused($"'--{name}=false' turns {name} off, and '--{address}' turns it on: write one of them."));

        // a debug run shows each step's time, so its call stacks time their frames, unless the run set timing itself
        var timing = store.Address(typeof(global::app.call.setting.@this), "timing");
        if (On("debug") && !values.Has(timing)) store.Set(timing, true);

        var user = app.actor.list.User.Context;
        // test mode's session first: the app is testing from here, so what a set loads opens in memory
        if (On("test")) await app.test.list.Open();

        var variable = Variable is null ? null : await Variable.Value();
        if (variable != null)
            foreach (var entry in variable.Entries(user)) await user.Variable.Set(entry.Name, entry);

        if (On("debug"))
        {
            app.Debug = new Debug(system.Context);
            if (await app.Debug.Activate() is { } refused) return system.Context.Error(refused);
        }

        var goal = Goal is null ? null : (await Goal.Value())?.ToString();
        // test mode: what it tests is the goal (a folder or a .test.goal) unless a path is given; neither, the app's folder
        if (On("test") && variable?.Has("path") != true)
            await user.Variable.Set("path", goal == null ? app.filesystem.root
                : global::app.type.item.path.@this.Resolve("/" + goal.TrimStart('/', '\\'), user));

        if (On("build"))
        {
            app.Build = new global::app.module.build.@this(system.Context);
            if (variable?.Has("path") != true) await user.Variable.Set("path", app.filesystem.root);
            // a build that skips the cache flows down to llm.query as llm's cache setting
            var cache = (await system.Context.Setting.Get<global::app.module.build.setting.@this>()).Cache;
            if (cache.Value == global::app.module.cache.type.cache.skip)
                store.Set(store.Address(typeof(global::app.module.llm.setting.@this), "cache"), cache);
        }

        // the goal it runs: test mode runs the system test runner on what it tests; else the .goal named (Start when none)
        if (app.Mode.Value == global::app.Mode.Test)
            return await system.Context.Variable.Set("goalFile", "/system/test.goal");
        var source = goal ?? "Start";
        if (!source.EndsWith(".goal", StringComparison.OrdinalIgnoreCase)) source += ".goal";
        return await system.Context.Variable.Set("goalFile", "/" + source.TrimStart('/', '\\'));
    }

    /// <summary>What this start's settings set, by the address each is kept at (<c>--test.setting.timeout=5s</c> is the
    /// path <c>test.setting.timeout</c> and its value), every one checked by the setting it names in
    /// <paramref name="store"/>. The first a setting refuses (a path no setting goes by, an option it doesn't have, a
    /// value its option can't take) is the answer. Nothing is written.</summary>
    internal async Task<data.@this<global::app.type.item.dict.@this>> Values(global::app.actor.setting.@this store, global::app.actor.context.@this context)
    {
        var values = new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)]);
        if (Setting is null || await Setting.Value() is not { } given) return context.Ok(values);
        foreach (var name in given.KeyNames)
        {
            var setting = store.Find(name);
            if (!setting.Success) return context.Error<global::app.type.item.dict.@this>(setting.Error!);
            // the setting's convert walk reads the CLR value the line gave: the boundary where a value meets its option
            var set = (await setting.Value())!.Apply(name, given.Clr(name, typeof(object)), context);
            if (!set.Success) return set;
            foreach (var entry in (await set.Value())!.Entries(context)) values.Set(entry.Name, entry);
        }
        return context.Ok(values);
    }

    private static bool IsProperty(string arg)
        => !string.IsNullOrWhiteSpace(arg) && (arg.StartsWith("--") || arg.Contains('='));

    // A dotted word that is no path (no separator, not ./ or ../, not a .goal): a setting's path missing its --.
    private static bool IsSettingPath(string arg)
        => arg.Contains('.') && !arg.StartsWith('.') && !arg.Contains('/') && !arg.Contains('\\')
           && !arg.EndsWith(".goal", StringComparison.OrdinalIgnoreCase);

    // What the line can't be read as, why: the run's answer (ArgumentRefused).
    private static global::app.error.@this Refused(string why) => new(why, "ArgumentRefused", 400);

    // a property's key: its name whatever its case, and whether it is a flag
    private sealed class Key : IEqualityComparer<(string Name, bool IsFlag)>
    {
        public bool Equals((string Name, bool IsFlag) x, (string Name, bool IsFlag) y)
            => x.IsFlag == y.IsFlag && string.Equals(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string Name, bool IsFlag) key)
            => System.HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(key.Name), key.IsFlag);
    }
}
