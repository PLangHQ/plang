namespace PLang.Tests.Shared;

/// <summary>
/// Concise goal construction for tests — instead of the nested
/// <c>new Goal { Step = new GoalSteps { new Step { Action = new StepActions {
/// new PrAction { Property = ... } } } } }</c>, write:
///
/// <code>
/// var goal = Make.Goal(ctx, "MyGoal",
///     Make.Step("write out %name%",
///         Make.Action(ctx, "output", "write", ("Content", "Hi %name%"))),
///     Make.Step("if it matches",
///         Make.Action(ctx, "condition", "if", ("Left", "%x%"), ("Operator", "="), ("Right", 1))));
/// </code>
///
/// Every value is built with the test's own context <c>ctx</c> — its app's modules and types.
/// Step <c>Index</c> is assigned by position; <c>Path</c> defaults to
/// <c>/{name}.goal</c>. Pair it with <see cref="RealGoalLoad.ViaChannel"/> to load
/// the goal through the real read path.
/// </summary>
public static class Make
{
    /// <summary>A step spec — text + indent + actions. Indexed when the goal is built.</summary>
    public readonly record struct StepDef(
        string Text, int Indent, global::app.goal.step.action.@this[] Actions);

    public static StepDef Step(string text, params global::app.goal.step.action.@this[] actions)
        => new(text, 0, actions);

    /// <summary>A nested step — <paramref name="indent"/> &gt; 0 makes it a child of the
    /// preceding shallower step (orchestration / branch bodies depend on indent).</summary>
    public static StepDef Step(string text, int indent, params global::app.goal.step.action.@this[] actions)
        => new(text, indent, actions);

    /// <summary>
    /// An action with its parameters. A parameter's <b>type comes from its value</b>
    /// (born-typed, like the runtime): <c>("Count", 5)</c> → number, <c>("On", true)</c>
    /// → bool, <c>("Content", "Hi %name%")</c> → text. To <b>declare</b> a type that
    /// differs from the value's natural one — a write-target <c>variable</c>, a date
    /// written as a string, etc. — use <see cref="Param"/>: <c>Make.Param("Name",
    /// "relative", "variable")</c>.
    /// <para>The action knows no step (<c>Step</c> is null — it is made through <c>catalog.Program(null)</c>), even inside
    /// <see cref="Goal(global::app.actor.context.@this, string, string, StepDef[])"/>: its call frame has no goal, so
    /// what reads the running goal from that frame (<c>%!app.goal%</c>, a relative path's folder) finds none. A
    /// <c>.pr</c>'s reader gives each action its step; a test that needs the running goal pushes the goal's frame
    /// itself (<c>context.call.Push(goal, await context.call.Setting())</c>).</para>
    /// </summary>
    public static global::app.goal.step.action.@this Action(global::app.actor.context.@this context,
        string module, string actionName, params (string name, object? value)[] parameters)
    {
        // made by its catalog element, as the reader makes it: an on.error / on.cache / on.timeout is a clause
        var owner = context.App.Module(module);
        var catalog = owner[actionName];
        var action = catalog?.Program(null)
            ?? new global::app.goal.step.action.@this(context.App.type.list) { Module = owner, Name = actionName };
        foreach (var (name, value) in parameters) action.Property.Add(Row(context, catalog, name, value));
        return action;
    }

    /// <summary>A row of <paramref name="catalog"/>'s action as the build writes it. A ready Data keeps its explicit
    /// type; a string carrying a %ref% (full or embedded) borns as text/template="plang" (the builder stamps this on
    /// any %var% value, so the read fills the holes against live variables); any other literal is typed as its slot,
    /// as the build types it — an open item slot, or a name its action doesn't have, borns its natural type.</summary>
    public static global::app.type.property.@this Row(global::app.actor.context.@this context,
        global::app.goal.step.action.@this? catalog, string name, object? value)
    {
        return Property(value is global::app.data.@this typed
            ? typed
            : value is string s && System.Text.RegularExpressions.Regex.IsMatch(s, "%[^%]+%")   // text.HasVariable's detector (%!data% too)
                ? Built(context, name, s, new global::app.type.@this("text", template: new global::app.type.item.template.kind.plang.@this()))
                // a list/dict the programmer wrote holding a %variable% is marked too, as the builder marks it
                : value is System.Collections.IEnumerable and not string && System.Text.RegularExpressions.Regex.IsMatch(
                        System.Text.Json.JsonSerializer.Serialize(value), "%[^%]+%")
                    ? TemplateStamp.Container(name, value, context)
                    : value != null && catalog?.Property[name]?.Type is { Name: not "item" } slot
                        ? Built(context, name, value, slot)
                        : new global::app.data.@this(name, value, context: context));
    }

    /// <summary>The program property a test's Data describes — its name, type, value as held and bag.
    /// The program holds properties, never Data; a test authors the value as a Data and hands it over.</summary>
    public static global::app.type.property.@this Property(global::app.data.@this data)
        => new() { Name = data.Name, Type = data.Type, Value = data.Peek(), Properties = data.Properties };

    /// <summary>A program property list from the Data a test authored — see <see cref="Property"/>.</summary>
    public static global::app.type.property.list.@this Properties(IEnumerable<global::app.data.@this> data)
    {
        var list = new global::app.type.property.list.@this();
        foreach (var d in data) list.Add(Property(d));
        return list;
    }

    /// <summary>A goal channel named <paramref name="name"/> running <paramref name="call"/> for <paramref name="actor"/>,
    /// born through its type from its settings — as channel.set births one.</summary>
    public static async Task<global::app.channel.type.goal.@this> GoalChannel(string name,
        global::app.goal.step.action.@this call, global::app.actor.@this actor)
    {
        var born = await actor.Context.App.type.list[typeof(global::app.channel.type.goal.@this)]
            .Create(new Dictionary<string, object?> { ["Name"] = name, ["Goal"] = call }, actor.Context);
        return (global::app.channel.type.goal.@this)born.Peek();
    }

    /// <summary>A <c>goal.call</c> action: <c>Name</c> is the goal, each argument one row of its
    /// <c>Parameter</c> list — the shape a callback slot holds.</summary>
    public static global::app.goal.step.action.@this Call(global::app.actor.context.@this ctx, string goal, params (string name, object? value)[] arguments)
    {
        if (arguments.Length == 0) return Action(ctx, "goal", "call", ("Name", goal));
        // A %ref% argument is an authored template, as the builder stamps it — it renders against
        // live variables when the callee reads it.
        var rows = arguments.Select(a => a.value is string s && System.Text.RegularExpressions.Regex.IsMatch(s, "%!?[A-Za-z_]")
            ? Built(ctx, a.name, s, new global::app.type.@this("text", template: new global::app.type.item.template.kind.plang.@this()))
            : new global::app.data.@this(a.name, a.value, context: ctx)).ToList();
        return Action(ctx, "goal", "call", ("Name", goal),
            ("Parameter", new global::app.type.item.list.@this(rows, ctx.App.type.list["list"])));
    }

    /// <summary>An llm.query tool: a <c>goal.call</c> action whose <c>Parameter</c> rows declare what
    /// the model supplies (a row with no value is required), optionally safe to run in parallel.</summary>
    public static global::app.goal.step.action.@this Tool(global::app.actor.context.@this ctx, string goal, bool parallel = false,
        List<global::app.data.@this>? parameter = null)
    {
        var tool = Action(ctx, "goal", "call", ("Name", goal));
        if (parameter is { Count: > 0 })
            tool.Property.Add(Property(new global::app.data.@this("Parameter", new global::app.type.item.list.@this(parameter, ctx.App.type.list["list"]), context: ctx)));
        if (parallel)
            tool.Property.Add(Property(new global::app.data.@this("Parallel", true, context: ctx)));
        return tool;
    }

    /// <summary>
    /// A parameter with an explicitly-declared type — used inside
    /// <see cref="Action"/>'s parameter list when the declared type differs from the
    /// value's natural type (e.g. <c>Make.Param("Name", "relative", "variable")</c>). For
    /// the common case where the value's own type is right, a plain
    /// <c>(name, value)</c> tuple is enough.
    /// </summary>
    public static (string name, object? value) Param(global::app.actor.context.@this context, string name, object? value, string type)
        => Param(context, name, value, new global::app.type.@this(type));

    /// <summary>
    /// A parameter carrying an explicit <paramref name="kind"/> (and optionally
    /// <paramref name="strict"/>) — the build-time refinement a <c>.pr</c> param carries
    /// in <c>{type:{name, kind, strict}}</c>. E.g. <c>Make.Param("type", null, "text",
    /// "md")</c> mirrors <c>as text/md</c>; <c>(…, "image", "gif", strict: true)</c>
    /// mirrors <c>as image/gif strict</c>. Round-trips through the read like any param.
    /// </summary>
    public static (string name, object? value) Param(global::app.actor.context.@this context,
        string name, object? value, string type, string kind, bool strict = false)
        => Param(context, name, value, new global::app.type.@this(type, kind, strict));

    /// <summary>A parameter with a fully-built type entity — for cases that construct
    /// <see cref="global::app.type.@this"/> directly.</summary>
    public static (string name, object? value) Param(global::app.actor.context.@this context,
        string name, object? value, global::app.type.@this type)
        => (name, Built(context, name, value, type));

    /// <summary>
    /// A value as the build writes it: a text the build marked a template is born the way a <c>.pr</c> row's
    /// value is — through its type's read, under the build's grant, holding the variables written in it (the
    /// list the build writes beside it). A template made straight from a raw string is content from outside,
    /// which holds none of its variables; a test authoring what the builder marks makes it here. Any other
    /// value is born as its type makes it.
    /// </summary>
    public static global::app.data.@this Built(global::app.actor.context.@this context, string name, object? value,
        global::app.type.@this declared)
    {
        var type = context.App.type.list[declared, context];
        if (type.Template == null || value is not string text)
            return new global::app.data.@this(name, value, type, context: context);
        var bytes = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(text);
        var utf8 = new System.Text.Json.Utf8JsonReader(bytes);
        utf8.Read();
        var written = new global::app.type.item.source(bytes, type,
            new global::app.type.item.variable.parser.@this(text, context.App.type.list).Variable, built: true);
        var reader = new global::app.type.item.kind.json.Reader(utf8, bytes, global::app.View.Out, context, written);
        var held = type.Read(ref reader);
        return new global::app.data.@this(name, held, context: context);
    }

    /// <summary>A text the build marked a template (<c>"Hi %name%"</c>), born as <see cref="Built(global::app.actor.context.@this, string, object?, global::app.type.@this)"/>
    /// births it.</summary>
    public static global::app.data.@this Built(global::app.actor.context.@this context, string name, string text)
        => Built(context, name, text, new global::app.type.@this("text", template: new global::app.type.item.template.kind.plang.@this()));

    /// <summary>A text parameter carrying an interpolation template (an embedded or full
    /// <c>%ref%</c>) — models the builder stamping <c>type.template="plang"</c> on a value
    /// that contains a <c>%var%</c>. The read fills the holes against live variables.</summary>
    public static (string name, object? value) Template(global::app.actor.context.@this context, string name, string value)
        => Param(context, name, value, new global::app.type.@this("text", template: new global::app.type.item.template.kind.plang.@this()));

    /// <summary>
    /// An action with its clauses after it (<c>on.error</c>, <c>on.cache</c>, <c>on.timeout</c>, made with
    /// <see cref="Action"/>) — attached to it the way a program's read attaches a step's code. Returns the action.
    /// </summary>
    public static global::app.goal.step.action.@this With(
        global::app.goal.step.action.@this action, params global::app.goal.step.action.@this[] clauses)
    {
        var code = new global::app.goal.step.action.list.@this(
            action.Module.App.type.list[typeof(global::app.goal.step.action.list.@this)]);
        code.Add(action);
        foreach (var clause in clauses) code.Add(clause);
        code.Attach();
        return action;
    }

    /// <summary>on.error's Recovery row — the actions that run to recover.</summary>
    public static (string name, object? value) Recovery(global::app.actor.context.@this context, params global::app.goal.step.action.@this[] actions)
    {
        var list = new global::app.goal.step.action.list.@this(context.App.type.list[typeof(global::app.goal.step.action.list.@this)]);
        foreach (var a in actions) list.Add(a);
        return ("Recovery", new global::app.data.@this("Recovery", list, context: context));
    }

    /// <summary>
    /// Attaches build-time <b>defaults</b> to an action — the param values a
    /// <c>.pr</c> carries in its <c>defaults</c> list (what the builder captured at
    /// build time). A default applies only when the same-named parameter is absent;
    /// an explicit parameter wins. Born-typed like any param. Returns the same action
    /// for nesting inside <see cref="Step"/>.
    /// </summary>
    public static global::app.goal.step.action.@this WithDefaults(global::app.actor.context.@this context,
        global::app.goal.step.action.@this action,
        params (string name, object? value)[] defaults)
    {
        foreach (var (name, value) in defaults)
            action.Default.Add(Property(value is global::app.data.@this typed
                ? typed
                : new global::app.data.@this(name, value, context: context)));
        return action;
    }

    public static global::app.goal.@this Goal(global::app.actor.context.@this context, string name, params StepDef[] steps)
        => Goal(context, name, $"/{name}.goal", steps);

    /// <summary>
    /// A goal at an explicit <paramref name="path"/> — for tests where the goal's
    /// folder matters (relative file-path resolution, parent traversal). The path
    /// rides the wire and is restored by the read, exactly like a <c>.pr</c> off disk.
    /// </summary>
    public static global::app.goal.@this Goal(global::app.actor.context.@this context, string name, string path, params StepDef[] steps)
    {
        var types = context.App.type.list;
        var goal = new global::app.goal.@this(types)
        {
            Name = name,
            Path = global::app.type.item.path.@this.Resolve(path, context),
        };

        var stepNode = goal.Step;
        for (int i = 0; i < steps.Length; i++)
        {
            var actionNode = new global::app.goal.step.action.list.@this(types[typeof(global::app.goal.step.action.list.@this)]);
            foreach (var action in steps[i].Actions)
                actionNode.Add(action);
            // the code is in: each clause attaches to the action before it, as the reader does
            actionNode.Attach();

            stepNode.Add(new global::app.goal.step.@this(types)
            {
                Goal = goal,
                Index = i,
                Line = new global::app.goal.step.line.@this { Indent = steps[i].Indent },
                Text = steps[i].Text,
                Code = actionNode,
            });
        }

        return goal;
    }

    /// <summary>
    /// Test-only construction convenience for a source-backed (lazy) Data — the production
    /// <c>data.FromRaw</c> dissolved into the type's build (<c>type.Make</c>'s first branch defers
    /// wire-raw to a lazy source). This is the same one-line compose the production call sites now
    /// write inline; kept here so the lazy-source behavior tests stay concise.
    /// </summary>
    public static global::app.data.@this FromRaw(object raw, global::app.type.@this type,
        global::app.actor.context.@this? context = null, string name = "")
        => new global::app.data.@this(name, type.Make(raw, context), context: context);

    /// <summary>
    /// Test-only: build a native list from a raw CLR sequence, wrapping each element as a Data
    /// row (nested raw sequences recurse). The production <c>list.@this.FromRaw</c> dissolved —
    /// runtime callers just pattern-match <c>is list.@this</c>; only test fixtures construct a
    /// native list from raw CLR, so that construction lives here.
    /// </summary>
    public static global::app.type.item.list.@this List(
        System.Collections.IEnumerable seq, global::app.actor.context.@this context)
    {
        var list = new global::app.type.item.list.@this(context.App.type.list["list"]);
        foreach (var item in seq)
        {
            if (item is global::app.data.@this existing) { list = list.Add(existing); continue; }
            object? element = item is System.Collections.IEnumerable and not string
                ? List((System.Collections.IEnumerable)item, context)
                : item;
            list = list.Add(new global::app.data.@this("", element, context: context));
        }
        return list;
    }

    /// <summary>Test-only: build a native dict from a raw CLR dictionary — each entry a Data row.
    /// Sibling of <see cref="List"/>; production callers construct through <c>type.Create</c>.</summary>
    public static global::app.type.item.dict.@this Dict(
        System.Collections.IDictionary raw, global::app.actor.context.@this context)
    {
        var d = new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)]);
        foreach (System.Collections.DictionaryEntry e in raw)
            d = d.Set(e.Key.ToString()!, e.Value);
        return d;
    }

    /// <summary>A table with the columns <paramref name="names"/>, each of a text, and <paramref name="rows"/>, each its
    /// values where the columns stand.</summary>
    public static global::app.type.table.@this Table(global::app.actor.context.@this context, string[] names, params object?[][] rows)
    {
        var type = context.App.type.list;
        return new(new(names.Select(name => new global::app.type.property.@this { Name = name, Type = type["text"] }), type["row"]),
            System.Collections.Immutable.ImmutableList.CreateRange<object?>(rows), type["table"]);
    }
}
