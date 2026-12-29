using System.Globalization;
using System.Reflection;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.CatalogTests;

/// <summary>
/// What an action's options are (<c>action.Property</c>): what the action's class says, asked as a run asks it.
/// </summary>
public class ActionOptionTests : NeverSetFixture
{
    // The slots plang fills itself, never a step's to write.
    private static readonly System.Type[] Filled =
    [
        typeof(global::app.module.IContext), typeof(global::app.module.IStep), typeof(global::app.module.IChannel),
        typeof(global::app.module.IStatic), typeof(global::app.module.IAction),
    ];

    private static string Line(string name, global::app.type.@this type, bool nullable, object? @default,
        bool input, bool implied, bool binds, bool isName)
        => $"{name}: {type.Name}{(type.kind is { IsEmpty: false } kind ? $"<{kind.Name}>" : "")}"
           + $" nullable={nullable}"
           + $" default={(@default == null ? "-" : $"{@default.GetType().FullName}:{System.Convert.ToString(@default, CultureInfo.InvariantCulture)}")}"
           + $" input={input} implied={implied} binds={binds} name={isName}";

    // The class itself, read here by reflection: what the action's list must say.
    private static IEnumerable<string> Class(System.Type clr, global::app.type.list.@this types)
    {
        var filled = Filled.Where(i => i.IsAssignableFrom(clr)).SelectMany(i => i.GetProperties().Select(p => p.Name))
            .ToHashSet(System.StringComparer.OrdinalIgnoreCase);
        foreach (var property in clr.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!typeof(global::app.data.@this).IsAssignableFrom(property.PropertyType)) continue;
            if (property.Name == "EqualityContract" || filled.Contains(property.Name)) continue;
            if (property.GetCustomAttribute<global::app.module.CodeAttribute>() != null) continue;

            var bare = System.Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            var value = bare.IsGenericType && bare.GetGenericTypeDefinition() == typeof(global::app.data.@this<>)
                ? bare.GetGenericArguments()[0] : bare;
            var type = value == typeof(global::app.data.@this) ? types["item"] : types[value]!;

            var nullable = System.Nullable.GetUnderlyingType(property.PropertyType) != null
                || new NullabilityInfoContext().Create(property).WriteState == NullabilityState.Nullable;

            var written = property.GetCustomAttribute<global::app.module.DefaultAttribute>()?.Value;
            var own = value.GetInterfaces().Any(i => i.IsGenericType
                    && i.GetGenericTypeDefinition() == typeof(global::app.type.item.IDefault<>))
                ? value.GetProperty("Default", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) : null;
            var @default = written != null && value.IsGenericType
                    && value.GetGenericTypeDefinition() == typeof(global::app.type.item.choice.@this<>)
                ? value.GetMethod("Create", BindingFlags.Public | BindingFlags.Static,
                        [typeof(object), typeof(global::app.type.@this)])!.Invoke(null, [written, type])
                : written ?? own;

            yield return Line(property.Name, type, nullable, @default,
                property.GetCustomAttribute<global::app.Attributes.InputAttribute>() != null,
                property.GetCustomAttribute<global::app.Attributes.ImpliedAttribute>() != null,
                property.GetCustomAttribute<global::app.module.BindsAttribute>() != null,
                type.IsName || value == typeof(global::app.@event.on.@this));
        }
        if (typeof(global::app.module.IChannel).IsAssignableFrom(clr))
            yield return Line("channel", types["string"], true, null, false, false, false, types["string"].IsName);
    }

    private static IEnumerable<global::app.goal.step.action.@this> Actions(global::app.@this app)
        => app.module.list.Items().SelectMany(module => module.ActionNames.Select(name => module[name]!));

    [Test]
    public async Task EveryActionsOptions_AreWhatItsClassSays()
    {
        var wrong = new List<string>();
        var options = 0;
        foreach (var action in Actions(App).ToList())
        {
            var said = action.Property.Select(p => Line(p.Name, p.Type, p.Nullable, p.Default,
                p.IsInput, p.IsImplied, p.Binds, p.IsName)).ToList();
            var expected = Class(action.Class!, App.type.list).ToList();
            options += expected.Count;
            if (!said.SequenceEqual(expected))
                wrong.Add($"{action.Module.Name}.{action.Name}\n  says:  {string.Join(" | ", said)}\n  class: {string.Join(" | ", expected)}");
        }

        await Assert.That(options).IsGreaterThan(200);
        await Assert.That(string.Join("\n", wrong)).IsEqualTo("");
    }

    // which options hold records. Read by name, so it compiles before an option says it
    [Test]
    public async Task EveryActionsOptions_SayWhichHoldRecords()
    {
        var says = typeof(global::app.type.property.@this).GetProperty("Records",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(says).IsNotNull().Because("an option has no Records to ask");

        var wrong = new List<string>();
        var records = 0;
        foreach (var action in Actions(App).ToList())
            foreach (var option in action.Property)
            {
                var written = action.Class!.GetProperty(option.Name, BindingFlags.Public | BindingFlags.Instance)
                    ?.GetCustomAttribute<global::app.Attributes.RecordsAttribute>() != null;
                if (written) records++;
                if ((bool)says!.GetValue(option)! != written) wrong.Add($"{action.Module.Name}.{action.Name} {option.Name}");
            }

        await Assert.That(records).IsGreaterThan(0);
        await Assert.That(string.Join("\n", wrong)).IsEqualTo("");
    }

    // ---- a step's action holds what its step wrote ----

    // made to be read into (a .pr, formal) or composed in C#, it has no option of its own: never its class's
    [Test]
    public async Task AStepsAction_HasNoOptionsUntilItsStepsAreRead()
    {
        var wrong = new List<string>();
        var actions = Actions(App).ToList();
        foreach (var action in actions)
        {
            var name = $"{action.Module.Name}.{action.Name}";
            // the class's are asked first: what must not come along is there to come
            var offered = action.Property.Count;
            var program = action.Program(null).Property.Count;
            var composed = new global::app.goal.step.action.composed.@this(action.Module.Create(action.Name, Ctx)!, Ctx)
                .Property.Count;
            if (program != 0 || composed != 0)
                wrong.Add($"{name}: of {offered}, a step's has {program}, a composed one {composed}");
        }

        await Assert.That(actions.Count).IsGreaterThan(100);
        await Assert.That(string.Join("\n", wrong)).IsEqualTo("");
    }

    // ---- the two checks before an action starts ----

    [Test]
    public async Task AnOptionTheActionNoLongerHas_AsksForARebuild()
    {
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(App, Make.Goal(Ctx, "Start",
            Make.Step("call Report", Make.Action(Ctx, "goal", "call", ("Name", "Report"), ("Gone", 1)))));

        var result = await goal.Start(Ctx);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("UnknownProperty").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("Gone");
        await Assert.That(result.Error.Message).Contains("rebuild the goal");
    }

    // channel is an option of an action that writes to one, though its class has no such slot
    [Test]
    public async Task AStepNamingAChannel_IsNotAnOldPr()
    {
        Listen();

        var result = await Run("output.write(Data=\"hello\", channel=\"output\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("hello");
    }

    [Test]
    [Arguments("output.write(Data=%missing%)", "%missing%")]
    [Arguments("goal.call(Name=\"Report\", Parameter=[{id: %missing%}])", "%missing%")]
    [Arguments("math.add(A=%first%, B=%second%)", "%first%")]
    // the class's order says which is named, not the step's
    [Arguments("math.add(B=%second%, A=%first%)", "%first%")]
    public async Task AMissingVariableInAnOption_StopsTheStep(string formal, string variable)
        => await Stops(await Run(formal), variable);

    // an option that takes a name is where the step writes: never a missing variable
    [Test]
    public async Task ANameOption_IsNotReadAsAVariable()
    {
        var result = await Run("variable.set(Name=%never%, Value=1)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("never")).IsEqualTo("1");
    }

    // an action is of the class it was made from: its name given to another class later changes nothing about it
    [Test]
    public async Task ANameGivenToAnotherClass_LeavesTheFirstActionItsOwnOptions()
    {
        App.module.Register("twice", "go", typeof(global::app.module.math.Add));
        var first = App.module.Named("twice")!["go"]!;
        App.module.Register("twice", "go", typeof(global::app.module.goal.Call));
        var second = App.module.Named("twice")!["go"]!;

        await Assert.That(first.Property["A"]).IsNotNull();
        await Assert.That(first.Property["Parallel"]).IsNull();
        await Assert.That(second.Property["Parallel"]).IsNotNull();
    }

    // ---- many apps asking at once ----

    [Test]
    public async Task ManyAppsAskingAtOnce_EachOptionIsThereOnce()
    {
        var apps = Enumerable.Range(0, 16).Select(_ => App.actor.list.User.Sub(Dir)).ToList();
        try
        {
            var names = Actions(App).Select(action => (Module: action.Module.Name, action.Name)).ToList();
            var said = new System.Collections.Concurrent.ConcurrentBag<(string Action, string Options)>();
            using var all = new System.Threading.Barrier(apps.Count);
            var asking = apps.Select(app => new System.Threading.Thread(() =>
            {
                all.SignalAndWait();
                foreach (var (module, name) in names)
                    said.Add(($"{module}.{name}",
                        string.Join(",", app.module.Named(module)![name]!.Property.Select(p => p.Name))));
            })).ToList();
            asking.ForEach(thread => thread.Start());
            asking.ForEach(thread => thread.Join());

            await Assert.That(said.Count).IsEqualTo(apps.Count * names.Count);
            foreach (var action in said.GroupBy(row => row.Action))
            {
                var options = action.Select(row => row.Options).Distinct().ToList();
                await Assert.That(options.Count).IsEqualTo(1).Because($"{action.Key}: {string.Join(" / ", options)}");
                var one = options[0].Split(',', System.StringSplitOptions.RemoveEmptyEntries);
                await Assert.That(one.Distinct().Count()).IsEqualTo(one.Length).Because($"{action.Key}: {options[0]}");
            }
        }
        finally { foreach (var app in apps) await app.DisposeAsync(); }
    }

    // an action's notes are read where they are first asked, so whoever reads their lines must hold the ones that were read
    [Test]
    public async Task ManyAppsAskingAtOnce_AnActionHasOneNote()
    {
        var apps = Enumerable.Range(0, 16).Select(_ => App.actor.list.User.Sub(Dir)).ToList();
        try
        {
            var names = Actions(App).Select(action => (Module: action.Module.Name, action.Name)).ToList();
            var asked = new System.Collections.Concurrent.ConcurrentBag<(string Action, global::app.type.item.note.@this Note)>();
            using var all = new System.Threading.Barrier(apps.Count);
            var asking = apps.Select(app => new System.Threading.Thread(() =>
            {
                foreach (var (module, name) in names)
                {
                    var action = app.module.Named(module)![name]!;
                    all.SignalAndWait();
                    asked.Add(($"{module}.{name}", action.Note));
                }
            })).ToList();
            asking.ForEach(thread => thread.Start());
            asking.ForEach(thread => thread.Join());

            await Assert.That(asked.Count).IsEqualTo(apps.Count * names.Count);
            var several = asked.GroupBy(row => row.Action)
                .Where(action => action.Select(row => row.Note).Distinct(System.Collections.Generic.ReferenceEqualityComparer.Instance).Count() > 1)
                .Select(action => action.Key).Order();
            await Assert.That(string.Join(", ", several)).IsEqualTo("");
        }
        finally { foreach (var app in apps) await app.DisposeAsync(); }
    }

    // ---- bytes ----

    // The first ask of goal.call's options in a root app, its handler already made (a run makes it either way): what
    // the ask itself allocates.
    private long FirstAsk(global::app.@this app)
    {
        var call = app.module.Named("goal")!["call"]!;
        _ = call.Resolver;
        var before = System.GC.GetAllocatedBytesForCurrentThread();
        var options = call.Property.Count;
        var bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
        if (options == 0) throw new System.InvalidOperationException("goal.call has no options");
        return bytes;
    }

    [Test]
    public async Task ARootAppsFirstAskOfGoalCallsOptions_IsCheap()
    {
        // between the class saying its options (9,600) and finding them by reflection (29,184 and up)
        const long bound = 20_000;

        await using var first = global::PLang.Tests.Root.App(Dir).Testing();
        FirstAsk(first);   // the process's own first time: JIT, .NET's caches

        await using var root = global::PLang.Tests.Root.App(Dir).Testing();
        var bytes = FirstAsk(root);

        await Assert.That(bytes).IsLessThan(bound).Because($"goal.call's first ask allocated {bytes:N0} bytes");
    }
}
