using number = global::app.type.item.number.@this;
using Kind = global::app.goal.step.pick.question.Kind;
using Place = global::app.goal.step.question.action.Place;

namespace app.goal.step.pick.list;

/// <summary>
/// The decider's reading of one step (<c>step.Pick</c>): what it answered about the step, and the picks
/// that answer means. Build-time only — never stored in the .pr.
///
/// <para>The decider is asked in two stages against one shared state. Stage 1 asks, per step, ONE
/// choice (which module does the main work) and a yes/no per common action. Stage 2 asks what stage 1
/// leaves open: the action of the first two modules no near-certain common action has settled (the main
/// one whatever its share, another with at least 0.1 of the choice and 0.2 of what the settled ones
/// leave), whether the step uses each of them (not the main one at 0.9 or more), an if's branches by
/// name, and — on a step stage 1 was unsure of (nothing scored 0.8) — which one of the popular actions
/// it uses.</para>
///
/// <para>The list owns the question ids (<c>s{index}_{question}</c>, <see cref="Key"/>) and takes
/// whatever answers carry its step's ids (<see cref="Take"/>) — there is no stage flag: a stage-1
/// answer and a stage-2 answer are told apart by their ids. It decides WHICH stage-2 questions are
/// asked (<see cref="Question"/>) from the same numbers its picks read; the decider template writes
/// their words.</para>
/// </summary>
// Not itself enumerable: a template reads it by member (step.Pick.Question, step.Pick.Item), and a
// template engine turns anything enumerable into a bare array, losing its members.
public sealed class @this
{
    // The decider's cuts: a common action scored at or above Near is certain, and settles its module, which skips stage 2;
    // a module beside the main one is asked too with Least of the choice and Runner of what the settled ones leave; a step
    // whose best score is under Sure is asked the popular choice; a picked if at or above Possible asks its branches by name.
    private const double Near = 0.9, Runner = 0.2, Least = 0.1, Sure = 0.8, Possible = 0.5;

    private readonly global::app.goal.step.@this _step;

    // What the decider answered about this step, by question.
    private readonly Dictionary<string, number?> _module = new();                        // stage 1: module → its share of the choice
    private readonly Dictionary<string, number?> _named = new();                         // stage 1: common action → yes/no
    private readonly Dictionary<string, (string? Action, number? Confidence)> _choice = new();   // stage 2: module → its action
    private readonly Dictionary<string, number?> _also = new();                          // stage 2: module → does the step use it
    private readonly Dictionary<string, number?> _branch = new();                        // stage 2: branch → yes/no
    private Dictionary<string, number?>? _popular;                                       // stage 2: popular action → share; null when not asked
    // stage 2: module.action.Option → the offer chosen for it, with the option it is for
    private readonly Dictionary<string, (global::app.type.property.@this Property, global::app.type.item.@this Value)> _option = new();
    // The options of a closed set (a choice's options, a bool's true and false) the decider says the step doesn't give
    private readonly Dictionary<string, global::app.type.property.@this> _none = new();

    private List<pick.@this> _items = new();
    private List<question.@this> _question = new();

    // The app's modules by name, awaited once when the answer is taken — what the picks are made from.
    private Dictionary<string, global::app.module.@this> _modules = new(StringComparer.OrdinalIgnoreCase);

    public @this(global::app.goal.step.@this step)
    {
        _step = step;
        Known = new(step.Code.Type);
    }

    /// <summary>The id of one of this step's questions: <c>s{index}_{question}</c>.</summary>
    public string Key(string question) => $"s{_step.Index}_{question}";

    /// <summary>The picks: each action the decider picked for the step, with its score.</summary>
    public IReadOnlyList<pick.@this> Item => _items;

    /// <summary>What stage 2 asks of this step — the questions stage 1 leaves open, by subject.</summary>
    public IReadOnlyList<question.@this> Question => _question;

    /// <summary>The modules stage 2 is about for this step, at most two, none of them settled by a
    /// near-certain common action — its state shows them in full.</summary>
    public IReadOnlyList<global::app.module.@this> Module => _moduleAsked;

    /// <summary>The step tests a condition: an if was picked, so its branches are asked by name.</summary>
    public bool IsCondition { get; private set; }

    /// <summary>Stage 1 was unsure of the step: it is offered the popular actions.</summary>
    public bool IsUnsure { get; private set; }

    private List<global::app.module.@this> _moduleAsked = new();

    /// <summary>What the prompt lists for the step, most certain first: the picks at 0.5 or more,
    /// the variable.set of a <c>write to %x%</c> whatever it scored, and on an unsure step the
    /// popular choice's options at the choice floor (0.2) or more — each with its mark.</summary>
    public IReadOnlyList<listed.@this> Listed => _listed;

    /// <summary>The step's starting formal: its certain actions — a condition chain first, in chain
    /// order, the rest by score — <c>?</c> where a value is still needed, a certain clause right after
    /// the first action, a <c>write to %x%</c> filled in last.
    /// Null when nothing is certain.</summary>
    public string? Formal { get; private set; }

    private List<listed.@this> _listed = new();

    /// <summary>The code the step's certain picks already know, before the LLM answers — what the
    /// build's walk reads (<c>goal.step.list.Scope</c>): a certain loop.foreach over the step's first
    /// variable binding its item (<c>as %i%</c>, else <c>%item%</c>) first, then each other certain
    /// action as it is (its values still to fill), a certain <c>set %x% = </c>one literal or one variable,
    /// and a <c>write to %x%</c> last. Empty when nothing is certain.</summary>
    public global::app.goal.step.action.list.@this Known { get; private set; }

    // The step's words the known code reads: its first variable, and a `%x% = ` that ends in one
    // literal (quoted text, a number, true/false) or one variable. The variables are the parser's;
    // the `=` is the symbol around them — no English word is read.
    private static readonly System.Text.RegularExpressions.Regex Assigns = new(@"^\s*=(?!=)");
    private static readonly System.Text.RegularExpressions.Regex Literal = new(@"^(""(?:[^""\\]|\\.)*""|-?\d+(?:\.\d+)?|true|false)$");

    // The step's variables in the order its words write them, each with where it ends in the words: the parser reads
    // the one that opens at each place.
    private IEnumerable<(global::app.type.item.variable.@this Variable, int End)> Placed()
    {
        var text = _step.Text;
        var parser = new global::app.type.item.variable.parser.@this(text, _step.Type.Types!);
        for (int at = 0; at < text.Length; at++)
        {
            if (parser.Read(at) is not { } v) continue;
            at += v.Text.Length - 1;
            yield return (v, at + 1);
        }
    }

    /// <summary>The step's first variable that names a value by members.</summary>
    internal global::app.type.item.variable.@this? First()
        => Placed().Select(p => p.Variable).FirstOrDefault(v => v.IsMembers);

    // The variable an assignment writes: `%x% = …` (not `==`), whatever it is set to.
    private global::app.type.item.variable.@this? Target()
        => Placed().FirstOrDefault(p => p.Variable.IsBare && Assigns.IsMatch(_step.Text[p.End..])).Variable;

    /// <summary><c>%x% = </c> ending in one literal or one bare variable: the variable and what it is set to.</summary>
    internal (string Name, string Value)? Assigned()
    {
        foreach (var (v, end) in Placed())
        {
            var rest = _step.Text[end..];
            if (!v.IsBare || Assigns.Match(rest) is not { Success: true } assign) continue;
            var value = rest[assign.Length..].Trim();
            if (Literal.IsMatch(value)) return (v.Text, value);
            // one bare variable, the whole of what follows
            if (new global::app.type.item.variable.parser.@this(value, _step.Type.Types!).Read(0) is { IsBare: true } one
                && one.Text.Length == value.Length) return (v.Text, value);
        }
        return null;
    }

    // Whether the build told the writer to keep what the step calculates with a set.
    private bool _keeps;

    /// <summary>The step may keep what it calculates with a <c>variable.set</c>, whatever the decider said of that action:
    /// a refusal tells the writer to add it. Whether the step's words change the variable it writes is asked instead
    /// (<see cref="global::app.goal.step.question.variable.@this"/>).</summary>
    internal void Keep() => _keeps = true;

    // Every action in the code, wherever it sits: the step's actions, the actions they hold, their
    // clauses' recovery, their bodies.
    private IEnumerable<global::app.goal.step.action.@this> Every(IEnumerable<global::app.goal.step.action.@this> actions)
    {
        foreach (var a in actions)
        {
            yield return a;
            foreach (var h in Every(a.Action.Select(held => held.Action))) yield return h;
            foreach (var child in a.Child.Items())
                foreach (var c in Every(child.Code.Items())) yield return c;
        }
    }

    /// <summary>The variable a <c>%x% = …</c> on a step that tests no condition writes (there `=`
    /// compares). Null when the words say none. A <c>write to %x%</c> is not read here — the decider
    /// offers variable.set and the writer fills its Name from the step like any other property.</summary>
    internal string? Writes()
        => !Tests && Target() is { } target ? target.Text : null;

    /// <summary>The top three of the popular choice (when the step was asked it), most probable first.</summary>
    public IReadOnlyList<(string Name, number? Score)> Top =>
        _popular == null ? [] : _popular.OrderByDescending(p => p.Value ?? (number)0.0).Take(3).Select(p => (p.Key, p.Value)).ToList();

    /// <summary>Takes this step's answers out of a decider answer (<c>{id: {choice, confidence,
    /// probabilities, noul}}</c>) — every id of its own, whichever stage asked it — and works out the
    /// picks and the stage-2 questions again. <paramref name="popular"/> is the popular actions an
    /// unsure step is offered.</summary>
    public async Task Take(dict answer, IEnumerable<string> popular, global::app.actor.context.@this context)
    {
        // A cached step is already built, and a step written in formal is its code: the decider is
        // asked nothing about either.
        if (_step.IsCached || _step.IsFormal) return;
        _modules = context.App.module.Modules.ToDictionary(m => m.Name, StringComparer.OrdinalIgnoreCase);
        var prefix = Key("");
        foreach (var entry in answer.Entries(context))
        {
            if (!entry.Name.StartsWith(prefix, StringComparison.Ordinal)) continue;
            if (await entry.Value() is not dict a) continue;
            var id = entry.Name[prefix.Length..];
            var noul = a.Get<number>("noul", context);
            if (id == "@module") await Share(a, context, _module);
            else if (id == "@popular") await Share(a, context, _popular = new());
            else if (id.StartsWith("@also.", StringComparison.Ordinal)) _also[id["@also.".Length..]] = noul;
            else if (id.StartsWith(OptionKey, StringComparison.Ordinal)) await Choose(id[OptionKey.Length..], await Choice(a, context), context);
            else if (id.StartsWith(KindKey, StringComparison.Ordinal)) await Refine(id[KindKey.Length..], await Choice(a, context), context);
            else if (id.StartsWith(StrictKey, StringComparison.Ordinal)) await Tighten(id[StrictKey.Length..], noul, context);
            else if (Branch(context).Any(b => $"{b.Module.Name}.{b.Name}" == id)) _branch[id] = noul;
            else if (id.Contains('.')) _named[id] = noul;
            else _choice[id] = (await Choice(a, context), a.Get<number>("confidence", context));
        }
        _items = Picks(context);
        _question = await Questions(popular, context);
        _moduleAsked = Asked(context).Select(m => _modules[m]).ToList();
        IsCondition = Tests;
        IsUnsure = Unsure(context);
        _listed = await Listing(context);
        Formal = await Prefill(context);
        Known = await Code(context.App.module, context);
    }

    // ---------------------------------------------------------------- the answer against the picks

    /// <summary>Where the step's code and the decider disagree: what refuses the code (a certain pick left out, an
    /// action held as a value that the decider did not list — a held goal.call excepted), the questions
    /// it is asked again before the code is refused for one action, and the warnings the code builds with (an action
    /// the decider was not sure of, one from the popular choice). A question is asked of an action the step's main
    /// work, a condition's body or a recovery runs unlisted, and of one left out that is certain only by its module's
    /// part of the work (<see cref="Part"/>). <paramref name="line"/> is the code as the answer writes it.</summary>
    public async Task<(List<string> Refused, List<global::app.goal.step.question.@this> Question, List<global::app.warning.@this> Warning)> Agree(
        global::app.goal.step.action.list.@this code, string line, global::app.actor.context.@this context)
    {
        var i = _step.Index;
        var used = code.Own.Distinct().ToList();
        // a certain action may sit anywhere in the step — `on error set %x% = …` sets inside the recovery
        var every = Every(code.Items()).ToList();
        var anywhere = every.Select(a => $"{a.Module.Name}.{a.Name}").Concat(used).ToHashSet();
        var refused = new List<string>();
        var question = new List<global::app.goal.step.question.@this>();
        void Ask(string action, Place place, string why)
            => question.Add(new global::app.goal.step.question.action.@this(i, action, place, _step.Text, line, why));
        foreach (var l in _listed.Where(l => l.Mark == listed.Mark.Certain && !anywhere.Contains(l.Name)))
        {
            var why = $"step {i} leaves out {l.Name}, which the decider is certain of ({l.Shown})";
            if (Through(l.Name) && Share(l.Name) < (number)Near) Ask(l.Name, Place.Left, why);
            else refused.Add(why);
        }
        // an option the decider says the step gives is in the code: chosen and left out refuses it, as a certain action
        // left out does — unless the value chosen is the option's default, which the code holds by leaving it out
        foreach (var (key, (property, value)) in _option)
        {
            var name = key[..key.LastIndexOf('.')];
            var actions = every.Where(a => $"{a.Module.Name}.{a.Name}" == name).ToList();
            // a capture's options aren't the step's to give: none is held to it
            if (actions.Count > 0 && !actions.Any(IsCapture) && actions.All(a => a[property.Name] == null) && !await property.IsDefault(value, context))
            {
                var option = new global::app.goal.step.action.formal.Writer(context);
                await option.Option(property.Name, value);
                refused.Add($"step {i}'s {name} leaves out {property.Name}, which the decider says the step gives: write {option}");
            }
        }
        // and the complement: an option of a closed set the decider says the step doesn't give, written, is invented
        foreach (var (key, property) in _none)
        {
            var name = key[..key.LastIndexOf('.')];
            if (every.Any(a => $"{a.Module.Name}.{a.Name}" == name && a[property.Name] != null))
                refused.Add($"step {i}'s {name} writes {property.Name}, which the step doesn't give: leave {property.Name} out");
        }
        // each action the code runs that the decider didn't list, by its place: one another action holds is refused, any
        // other is asked about
        var body = code.Items().SelectMany(a => a.Child.Items()).SelectMany(c => c.Code.Own);
        // a set the writer was told to add is asked about by the variable it writes
        var kept = _keeps && _listed.All(l => l.Name != "variable.set") ? code.Items()
            .Where(a => a.Module.Name == "variable" && a.Name == "set" && code.Uses(a) && a["Name"]?.Value is { IsVariable: true }).ToList() : [];
        // one of the program's the step doesn't name is refused as such, so nothing is asked of it
        foreach (var name in kept.Select(a => a["Name"]!.Value!.Variable[0])
                     .Where(v => !v.Code.Root.IsProgram || Placed().Any(p => p.Variable.Equals(v))).Select(v => v.Text)
                     .Distinct(StringComparer.OrdinalIgnoreCase))
            question.Add(new global::app.goal.step.question.variable.@this(i, name, _step.Text, line));
        var placed = code.Items().Except(kept).Select(a => (Action: $"{a.Module.Name}.{a.Name}", Place: Place.Main))
            .Concat(body.Select(name => (Action: name, Place: Place.Body)))
            .Concat(Held(code.Items()).Where(h => h.Action != "goal.call"));
        foreach (var (action, place) in placed.Distinct().Where(p => _listed.All(l => l.Name != p.Action)))
        {
            var why = $"{action} isn't one of step {i}'s actions ({string.Join(", ", _listed.Select(l => l.Name))})";
            if (place == Place.Inside) refused.Add(why);
            else Ask(action, place, why);
        }
        // the variable the step's words write is written by a variable.set somewhere in the step's code
        if (Writes() is { } variable && !every.Any(a => a.Module.Name == "variable" && a.Name == "set"
                && a["Name"]?.Value is { IsVariable: true } name && string.Equals(name.Variable[0].Text, variable, StringComparison.OrdinalIgnoreCase)))
            refused.Add($"step {i} says it writes {variable}, but no action writes it: end the step with variable.set(Name={variable}, Value=%!data%)");
        var warnings = new List<global::app.warning.@this>();
        foreach (var l in _listed.Where(l => used.Contains(l.Name)))
            if (l.Mark == listed.Mark.Possible)
                warnings.Add(new(context.App.type.list) { Key = "Unsure", Message = $"step {i} uses {l.Name}, which the decider was not sure of ({l.Shown})" });
            else if (l.Mark == listed.Mark.Popular)
                warnings.Add(new(context.App.type.list) { Key = "Popular", Message = $"step {i} uses {l.Name} from the decider's popular-action choice ({l.Shown}): unsure" });
        return (refused, question, warnings);
    }

    // The actions held as values — a property's action, a recovery's actions — with their bodies, and what those hold,
    // each with its place: what a clause holds is its recovery.
    private static IEnumerable<(string Action, Place Place)> Held(IEnumerable<global::app.goal.step.action.@this> actions)
    {
        foreach (var a in actions)
        {
            foreach (var (_, action) in a.Action)
            {
                var place = a is global::app.goal.step.action.clause.@this ? Place.Recovery : Place.Inside;
                yield return ($"{action.Module.Name}.{action.Name}", place);
                foreach (var child in action.Child.Items())
                    foreach (var name in child.Code.Own) yield return (name, place);
                foreach (var held in Held([action])) yield return held;
            }
            foreach (var child in a.Child.Items())
                foreach (var held in Held(child.Code.Items())) yield return held;
        }
    }

    // ---------------------------------------------------------------- what the prompt shows

    private async Task<List<listed.@this>> Listing(global::app.actor.context.@this context)
    {
        // how sure stage 1 was of each module stage 2 asked about — shown beside an action picked through one
        var modules = string.Join(", ", Asked(context).Select(m =>
            $"{m} {((double)(_module.GetValueOrDefault(m) ?? (number)0.0)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}"));
        var shown = new List<(string Name, number Score)>();
        foreach (var p in _items)
            if (p.Score is { } s && s >= (number)Possible) shown.Add((p.Name, s));
        var popular = Popular();
        foreach (var (name, score) in popular)
            if (shown.All(p => p.Name != name)) shown.Add((name, score));
        // an action picked through its module is certain only when its module is too: its score answers whether the
        // step uses the module (or which of its actions), and a module the decider is unsure of leaves the step's
        // words to decide
        bool Certain(string name) => !Through(name) || Part(name.Split('.')[0]) >= (number)Near;
        // most certain first; equal scores keep their order
        var listing = new List<listed.@this>();
        foreach (var p in shown.OrderByDescending(p => p.Score))
            listing.Add(new listed.@this
            {
                Name = p.Name, Score = p.Score,
                Mark = p.Score >= (number)Near && Certain(p.Name) ? listed.Mark.Certain
                     : popular.ContainsKey(p.Name) && !(_items.FirstOrDefault(i => i.Name == p.Name)?.Score is { } score && score >= (number)Possible)
                         ? listed.Mark.Popular
                     : listed.Mark.Possible,
                Module = modules.Length > 0 && Through(p.Name) ? modules : null,
                Option = (await Chosen(Catalog(p.Name, context), context)).Select(c => c.Written).ToList(),
            });
        return listing;
    }

    // Whether `name` was picked through its module (stage 2), not by its own stage-1 score.
    private bool Through(string name) => _items.FirstOrDefault(i => i.Name == name)?.From is From.YesNo or From.Choice;

    // The stage-1 share of `name`'s module.
    private number Share(string name) => _module.GetValueOrDefault(name.Split('.')[0]) ?? (number)0.0;

    // The popular choice's options at the choice floor or more.
    private Dictionary<string, number> Popular() =>
        (_popular ?? new()).Where(p => (p.Value ?? (number)0.0) >= (number)Runner).ToDictionary(p => p.Key, p => p.Value ?? (number)0.0);

    private async Task<string?> Prefill(global::app.actor.context.@this context)
    {
        var certain = _listed.Where(l => l.Mark == listed.Mark.Certain)
            .Select(l => Catalog(l.Name, context)).Where(a => a != null).Select(a => a!).ToList();
        // a lone if — no elseif or else listed, nothing indented below the step — holds the step's other actions in
        // its { }
        var chain = _listed.Any(l => l.Name is "condition.elseif" or "condition.else");
        var below = _step.Goal is { } goal && _step.Index < goal.Step.CountRaw
                    && ReferenceEquals(goal.Step[_step.Index], _step) && goal.Step.Body(_step.Index).CountRaw > 0;
        var nests = certain.Count(a => a.Link == 0) == 1 && !chain && !below;
        // each certain action takes its own place: the test a lone if is asked of before it (a step whose answer goes
        // to its own destination has no such test), the chain in its order, the rest after — a tie in the scores
        // never puts a body's action before its if
        certain = certain.OrderBy(a => a.Place(nests)).ToList();
        var line = new line.@this(nests);
        foreach (var action in certain) action.Prefill(line, this, await Call(action, context));
        return line.ToString();
    }

    // The known code, written in formal and read the way an answer is read. A line that doesn't read
    // knows nothing.
    private async Task<global::app.goal.step.action.list.@this> Code(
        global::app.module.@this modules, global::app.actor.context.@this context)
    {
        var certain = _listed.Where(l => l.Mark == listed.Mark.Certain).Select(l => Catalog(l.Name, context))
            .Where(a => a != null).Select(a => a!).ToList();
        var line = new line.@this(nests: false);
        foreach (var action in certain) await action.Know(line, this, context);
        if (line.ToString() is not { } known) return new(_step.Code.Type);
        var read = await new global::app.goal.step.action.formal.Reader(_step, modules).Read(known, context);
        if (read.Success) return (global::app.goal.step.action.list.@this)read.Peek()!;
        await (context.App.debug?.Write($"build.pick: step {_step.Index}'s known code does not read: {read.Error?.Message}", context) ?? Task.CompletedTask);
        return new(_step.Code.Type);
    }

    // One action as the pre-fill starts it: its required properties by name alone — a slot still to fill, nothing
    // the LLM could copy as a value — then each option the decider chose a value of (`Template=plang`; "none" leaves
    // it out), then each other optional property by name, marked `?` as the action's signature marks it (`Type?`,
    // `Signature?`): the LLM's to write when the step names it, else to leave out.
    private async Task<string> Call(global::app.goal.step.action.@this action, global::app.actor.context.@this context)
    {
        var chosen = await Chosen(action, context);
        // a property the decider chose a value of is written with it, not as a slot still to fill
        var open = action.Property.Where(p => chosen.All(c => c.Property != p)).ToList();
        var given = open.Where(p => p.Required).Select(p => p.Name)
            .Concat(chosen.Select(c => c.Written))
            .Concat(open.Where(p => !p.Required).Select(p => $"{p.Name}?"));
        return $"{action.Module.Name}.{action.Name}({string.Join(", ", given)})";
    }

    /// <summary>The options the decider chose a value of for <paramref name="action"/>, each as formal writes an option
    /// (<c>Template="plang"</c>, <c>Item=%value%</c>, <c>Name="Page"</c>, a bare <c>Permission</c> the writer fills). What
    /// the starting line writes and what the listed action carries: one reading, so they never drift.</summary>
    internal async Task<List<(global::app.type.property.@this Property, string Written)>> Chosen(
        global::app.goal.step.action.@this? action, global::app.actor.context.@this context)
    {
        if (action == null) return [];
        var asked = $"{action.Module.Name}.{action.Name}.";
        var chosen = new List<(global::app.type.property.@this, string)>();
        foreach (var (key, (property, value)) in _option)
            if (key.StartsWith(asked, StringComparison.Ordinal))
            {
                var writer = new global::app.goal.step.action.formal.Writer(context);
                await writer.Option(property.Name, value);
                chosen.Add((property, writer.ToString()));
            }
        return chosen;
    }

    // The option `key` (module.action.Option) takes the offer the decider chose — the one shown as `choice`; "none", or
    // a text no offer shows, leaves the option out.
    private async Task Choose(string key, string? choice, global::app.actor.context.@this context)
    {
        _option.Remove(key);
        _none.Remove(key);
        var at = key.LastIndexOf('.');
        if (choice is null || at < 0 || Catalog(key[..at], context) is not { } action
            || action[key[(at + 1)..]] is not { } property) return;
        // none, out of a closed set: the step gives no such option. Out of an open one (the step's variables, a goal's
        // name), none is the decider's guess and the writer may know better.
        if (choice == question.@this.None)
        {
            if (property.Type.IsClosed) _none[key] = property;
            return;
        }
        foreach (var offer in await Offered(action, property, context))
            if (await Shown(offer, context) == choice) { _option[key] = (property, offer); return; }
    }

    // What `property` of `action` is offered in this step: what its type offers (a closed set its options, a
    // collection the members the step can name, any other the step's variables) — but never a variable the action
    // itself binds when the step names none (foreach's %item%), which is choosing none. The question shows these,
    // and a pick is matched against these.
    private async Task<List<global::app.type.item.@this>> Offered(global::app.goal.step.action.@this action,
        global::app.type.property.@this property, global::app.actor.context.@this context)
    {
        var variables = new HashSet<string>(StringComparer.Ordinal);
        foreach (var bound in action.Bound.Cast<global::app.type.item.@this>()) variables.Add(await Shown(bound, context));
        var offered = new List<global::app.type.item.@this>();
        foreach (var offer in await property.Type.Offers(_step))
            if (!variables.Contains(await Shown(offer, context))) offered.Add(offer);
        return offered;
    }

    // An offer as the decider is shown it: its text, as a text channel writes it (`%field%`, `plang`, `Page`).
    private async Task<string> Shown(global::app.type.item.@this offer, global::app.actor.context.@this context)
    {
        using var stream = new System.IO.MemoryStream();
        var writer = new global::app.type.item.text.Writer(stream, System.Text.Encoding.UTF8,
            (await context.Setting.Get<global::app.setting.@this>()).Culture, global::app.View.Out, context);
        await offer.Output(writer);
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    // Each offer as the decider is shown it.
    private async Task<List<string>> Shown(IEnumerable<global::app.type.item.@this> offers, global::app.actor.context.@this context)
    {
        var shown = new List<string>();
        foreach (var offer in offers) shown.Add(await Shown(offer, context));
        return shown;
    }

    private global::app.goal.step.action.@this? Catalog(string name, global::app.actor.context.@this context)
    {
        var parts = name.Split('.', 2);
        return _modules.TryGetValue(parts[0], out var module) ? module[parts[1]] : null;
    }

    // A choice's answer as each option's share: its probabilities, or its pick at its confidence.
    private async Task Share(dict answer, global::app.actor.context.@this context, Dictionary<string, number?> into)
    {
        if (answer.Get<dict>("probabilities", context) is { } probabilities)
        {
            foreach (var option in probabilities.Entries(context))
                into[option.Name] = await option.Value() as number;
            return;
        }
        if (await Choice(answer, context) is { } choice)
            into[choice] = answer.Get<number>("confidence", context);
    }

    // A choice's pick, read through its slot's own door.
    private async Task<string?> Choice(dict answer, global::app.actor.context.@this context)
        => answer.Get("choice", context) is { } slot ? (await slot.Value())?.ToString() : null;

    // The actions that may follow an if — the condition module's own branches (action.IsBranch).
    private List<global::app.goal.step.action.@this> Branch(global::app.actor.context.@this context)
    {
        var condition = _modules["condition"];
        return condition.ActionNames.OrderBy(a => a, StringComparer.Ordinal)
            .Select(a => condition[a]!).Where(a => a.IsBranch).ToList();
    }

    // ---------------------------------------------------------------- what stage 1 means

    // The modules of the choice, most probable first — only modules the app has.
    private List<(string Module, number Share)> Ranked() =>
        _module.Where(m => m.Value is not null && _modules.ContainsKey(m.Key))
               .Select(m => (m.Key, m.Value!))
               .OrderByDescending(m => m.Item2)
               .ToList();

    // Whether `action` is only the step's capture: a variable.set on a step whose main work (the decider's answer) is
    // another module's — it keeps that module's answer as it is, so its options (a Type, a Default) aren't the step's to
    // give; a step whose main work is variable's own (`set %x% = "5" as number`) still has them.
    private bool IsCapture(global::app.goal.step.action.@this action)
        => action.Module.Name == "variable" && action.Name == "set"
           && Ranked() is [var main, ..] && main.Module != "variable";

    // The modules a near-certain common action already answers. A clause answers none: it belongs to another action, so it
    // is never the step's main work and says nothing of what that is.
    private HashSet<string> Settled =>
        _named.Where(a => a.Value is { } p && p >= (number)Near).Select(a => a.Key.Split('.'))
            .Where(a => _modules.GetValueOrDefault(a[0])?[a[1]]?.Belongs(null) != true)
            .Select(a => a[0]).ToHashSet();

    // A module's share of the work the settled modules leave: its stage-1 share over 1 less the settled modules' shares.
    // Stage 1's choice is one-of, so a step of two modules splits it; the share a settled module takes is work already
    // answered, not doubt about this one, while a share no module claims stays doubt. 0 when the settled modules leave
    // nothing.
    private number Part(string module)
    {
        var ranked = Ranked();
        var settled = Settled;
        var left = ranked.Where(m => settled.Contains(m.Module)).Aggregate((number)1, (rest, m) => rest - m.Share);
        if (left <= (number)0) return 0;
        return ranked.Single(m => m.Module == module).Share / left;
    }

    // The modules stage 2 asks the action of, out of the first two not settled: the step's main module whatever its share,
    // another at or above Least that is at or above Runner of the work the settled ones leave.
    private List<string> Asked(global::app.actor.context.@this context)
    {
        var ranked = Ranked();
        var settled = Settled;
        return ranked.Where(m => !settled.Contains(m.Module)).Take(2)
            .Where(m => m.Module == ranked[0].Module || (m.Share >= (number)Least && Part(m.Module) >= (number)Runner))
            .Select(m => m.Module).ToList();
    }

    // The modules stage 2 asks "does the step use it" of: the main one under Near (its share of the
    // "main work" choice is not whether it is used), and any other it asks the action of.
    private List<string> YesNo(global::app.actor.context.@this context)
    {
        var ranked = Ranked();
        return Asked(context).Where(m => m != ranked[0].Module || ranked[0].Share < (number)Near).ToList();
    }

    // A picked if asks its branches by name.
    private bool Tests => _named.TryGetValue("condition.if", out var p) && p is { } s && s >= (number)Possible;

    // Stage 1 was unsure of the step: neither a common action nor a module scored Sure.
    private bool Unsure(global::app.actor.context.@this context)
    {
        var scores = _named.Values.Where(p => p is not null).Concat(Ranked().Select(m => (number?)m.Share)).ToList();
        return scores.Count == 0 || scores.Max()! < (number)Sure;
    }

    // ---------------------------------------------------------------- the picks

    private List<pick.@this> Picks(global::app.actor.context.@this context)
    {
        var picks = _named.Where(a => a.Value is not null)
            .Select(a => new pick.@this { Name = a.Key, Score = a.Value, From = From.Common }).ToList();
        var yesNo = YesNo(context);
        foreach (var m in Asked(context))
        {
            var module = _modules[m];
            string? action = module.Count == 1 ? module.ActionNames.Single() : _choice.GetValueOrDefault(m).Action;
            if (action == null) continue;
            var name = $"{m}.{action}";
            var asked = yesNo.Contains(m);
            var score = asked ? _also.GetValueOrDefault(m) : _module.GetValueOrDefault(m);
            // one pick per action, on the stronger evidence: a common action certain on its own stage-1 score (the one
            // the Near rule reads) stands — stage 2 can't add to it, and its module may be one the decider is unsure
            // of; below that, stage 2's answer is the pick when it is the stronger, as its own (module) pick
            if (picks.FirstOrDefault(p => p.Name == name) is { } common)
            {
                if (common.Score is { } certainty && (certainty >= (number)Near || score is not { } confirmed || confirmed <= certainty)) continue;
                picks.Remove(common);
            }
            picks.Add(new pick.@this
            {
                Name = name,
                Score = score,
                From = asked ? From.YesNo : From.Choice,
            });
        }
        foreach (var branch in Branch(context).Select(b => $"{b.Module.Name}.{b.Name}").Where(_branch.ContainsKey))
            picks.Add(new pick.@this { Name = branch, Score = _branch[branch], From = From.Branch });
        return picks;
    }

    // ---------------------------------------------------------------- stage 2's questions

    // An option question's id: @option.{module}.{action}.{option} — apart from a common action's ({module}.{action}).
    private const string OptionKey = "@option.";

    // A kind follow-up's id: @kindof.{module}.{action}.{option} — it refines the Option of the same key with the kind
    // (or, for a generic, the element) the next exchange picks.
    private const string KindKey = "@kindof.";

    // A strict follow-up's id: @strict.{module}.{action}.{option} — a yes/no that sets the Option's type strict.
    private const string StrictKey = "@strict.";

    private async Task<List<question.@this>> Questions(IEnumerable<string> popular, global::app.actor.context.@this context)
    {
        var questions = new List<question.@this>();
        if (Unsure(context))
            questions.Add(new question.@this
            {
                Id = Key("@popular"), Kind = Kind.Popular,
                Option = popular.Select(a => a.Split('.')).Select(a => _modules[a[0]][a[1]]!).ToList(),
            });
        if (Tests)
            foreach (var branch in Branch(context))
                questions.Add(new question.@this { Id = Key($"{branch.Module.Name}.{branch.Name}"), Kind = Kind.Branch, Branch = branch });
        var asked = Asked(context);
        foreach (var m in YesNo(context))
            questions.Add(new question.@this { Id = Key($"@also.{m}"), Kind = Kind.Use, Module = _modules[m], Also = asked[0] != m });
        foreach (var m in asked)
        {
            var module = _modules[m];
            if (module.Count == 1) continue;   // one action: nothing to decide
            questions.Add(new question.@this
            {
                Id = Key(m), Kind = Kind.Action, Module = module,
                Option = module.ActionNames.OrderBy(a => a, StringComparer.Ordinal).Select(a => module[a]!).ToList(),
            });
        }
        // the options whose notes ask: of each action certain from stage 1, and of every action of each module asked
        // its action here (a one-action module's one) — answered beside it; the starting line uses an answer only
        // when its action ends up certain
        var actions = _items.Where(p => p.Score is { } s && s >= (number)Near).Select(p => Catalog(p.Name, context))
            .Concat(asked.SelectMany(m => _modules[m].ActionNames.Select(a => _modules[m][a])))
            .Where(a => a != null).Select(a => a!).Distinct();
        foreach (var action in actions)
        {
            await action.Note.Value(context.Ok());
            // a capture (variable.set keeping another module's answer) is asked only which variable it keeps the result
            // in (Name) — never that answer's Type or Default, which aren't the step's to give
            var capture = IsCapture(action);
            foreach (var line in action.Note.Line)
            {
                if (line is not { Ask: not null, Name: { } named } || action[named.ToString()] is not { } property) continue;
                if (capture && property.Name is "Type" or "Default") continue;
                // an option with nothing to offer isn't asked
                var offers = await Shown(await Offered(action, property, context), context);
                if (offers.Count == 0) continue;
                questions.Add(new question.@this
                {
                    Id = Key($"{OptionKey}{action.Module.Name}.{action.Name}.{property.Name}"), Kind = Kind.Option,
                    Action = action, Property = property, Values = [.. offers, question.@this.None],
                });
            }
        }
        // a type a step coerced to may carry kinds a program names. Once the type is picked (an Option
        // answered with a type whose kind is still empty), a follow-up asks which kind — the type's own kind.list
        // (a number's int/decimal, an item's json), or, for a generic, the element type, offered the same way. A
        // kind already picked (a non-empty kind) ends it; a type with no program-named kind is not asked.
        foreach (var (key, (property, value)) in _option)
        {
            // only a slot that holds a type (a coercion: variable.set's Type, …) carries a kind or strict
            if (property.Type.ClrType != typeof(global::app.type.@this)) continue;
            // the pick is the type by its name (stage 2) or the refined type (after a refine)
            var picked = await Picked(value, context);
            // strict: a yes/no asked for any type coercion not yet strict — the step may mark a coercion strict with
            // or without a kind (`as image strict`), so it is asked independent of the kind
            if (!picked.Strict)
                questions.Add(new question.@this
                {
                    Id = Key($"{StrictKey}{key}"), Kind = Kind.Strict,
                    Action = Catalog(key[..key.LastIndexOf('.')], context), Property = property, Of = picked.Name,
                });
            // the kind: asked only while the kind is still empty and the type offers program-named kinds
            if (!picked.kind.IsEmpty) continue;
            var kinds = await KindsOffered(picked, context);
            if (kinds.Count == 0) continue;
            questions.Add(new question.@this
            {
                Id = Key($"{KindKey}{key}"), Kind = Kind.KindOf,
                Action = Catalog(key[..key.LastIndexOf('.')], context), Property = property, Of = picked.Name,
                Values = [.. kinds, question.@this.None],
            });
        }
        return questions;
    }

    // The type a Type option picked: the kinded type once a refine set it, else the type named by the offer the
    // stage-2 choice chose (its text).
    private async Task<global::app.type.@this> Picked(global::app.type.item.@this value, global::app.actor.context.@this context)
        => value as global::app.type.@this
           ?? context.App.type.list[new global::app.type.@this(await Shown(value, context)), context];

    // What a picked type offers as its kind: a generic (list, dict) is asked its element — any type, offered as the
    // Type question is; any other type offers its own kind.list, less the internal (host) kinds a program never
    // writes. The strings are the choices the follow-up shows and the pick is matched against.
    private async Task<List<string>> KindsOffered(global::app.type.@this picked, global::app.actor.context.@this context)
    {
        if (picked.Name is "list" or "dict")
            return await Shown(await context.App.type.list.Offers(_step), context);
        return picked.kind.list(context).Items()
            .Where(k => !k.kind.IsEmpty && !k.Internal)
            .Select(k => k.kind.Name).ToList();
    }

    // The kind follow-up's answer refines the Option it belongs to: the picked type gains the kind (a scalar's
    // sub-sort) or the element (a generic's), as the full type {name, kind}. "none" leaves the type bare.
    private async Task Refine(string key, string? kind, global::app.actor.context.@this context)
    {
        if (kind is null || kind == question.@this.None || !_option.TryGetValue(key, out var option)) return;
        var picked = await Picked(option.Value, context);
        // keep a strict already set by the strict follow-up (the two answers ride the same stage-3 exchange)
        var kinded = context.App.type.list[new global::app.type.@this(picked.Name, kind, picked.Strict), context];
        _option[key] = (option.Property, kinded);
    }

    // The strict follow-up's answer: a yes (noul at the possible floor or more) makes the Option's type strict, born
    // through the type's constructor, keeping whatever kind a kind follow-up has already set. A no leaves it as is.
    private async Task Tighten(string key, number? noul, global::app.actor.context.@this context)
    {
        if (noul is not { } yes || !(yes >= (number)Possible) || !_option.TryGetValue(key, out var option)) return;
        var picked = await Picked(option.Value, context);
        var strict = context.App.type.list[
            new global::app.type.@this(picked.Name, picked.kind.IsEmpty ? null : picked.kind.Name, true), context];
        _option[key] = (option.Property, strict);
    }
}
