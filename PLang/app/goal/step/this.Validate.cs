namespace app.goal.step;

// The step judges itself through its action chain — the chain's verdict is the step's cause, and
// the step adds only what it alone knows: which step it is, and whether its code holds what its words
// say.
public sealed partial class @this
{
    /// <summary>What is wrong with this step's code, or null when nothing is. The verdict keeps its
    /// cause's key — an `on error key "ElseWithoutIf"` sees what went wrong, not only that a step did.
    /// Whether an answer holds what the step's words say is the answer's check (<see cref="Cover"/>,
    /// asked where the answer is read): a build may change the code after that (goal.call writes a
    /// callee's name as its address), and the code still holds.</summary>
    public async System.Threading.Tasks.Task<global::app.error.@this?> Validate(
        global::app.actor.context.@this context)
    {
        // A step the build could not fix has no actions and says why (Error): that is its verdict. It is saved so
        // — the goal that holds it does not start — rather than the whole goal refused at save.
        if (Error != null) return null;
        var invalid = await Code.Validate(context);
        // what no action of it can say: whether it may be a step of its goal, when that sets up a data source
        if (invalid == null && await context.App.goal.list.Setup.source.Build(this) is { } build) invalid = await build.Validate(this);
        if (invalid == null) return null;
        var causes = new List<global::app.error.@this> { invalid };
        var first = causes[0];
        return new global::app.error.StepError(
            $"step {Index} '{Text}': {string.Join("; ", causes.Select(c => c.Message))}", this, first.Key, first.Status) { list = causes };
    }

    // A quoted literal ("…", or '…' when not inside a word, so `don't` is not one); a number that stands
    // alone. These, and a %variable% (the parser's), are plang's own markers — no human language is read. A step's
    // words are its author's: each read is bounded — linear where the pattern has no lookaround, else timed.
    private static readonly System.TimeSpan Timeout = System.TimeSpan.FromSeconds(1);
    private static readonly System.Text.RegularExpressions.Regex Literal = new(@"""([^""]*)""|(?<!\w)'([^']*)'(?!\w)",
        System.Text.RegularExpressions.RegexOptions.None, Timeout);
    private static readonly System.Text.RegularExpressions.Regex Number = new(@"(?<![\w.])-?\d+(?:\.\d+)?(?![\w.])",
        System.Text.RegularExpressions.RegexOptions.None, Timeout);
    private static readonly System.Text.RegularExpressions.Regex Quoted = new(@"""(?:[^""\\]|\\.)*""",
        System.Text.RegularExpressions.RegexOptions.NonBacktracking);
    // A path a step writes bare: a word starting `/`, `./` or `../` (`pack /photos to /backup/photos.tar.gz`) — never
    // inside a word (`and/or`) or a url (`http://`).
    private static readonly System.Text.RegularExpressions.Regex BarePath = new(@"(?<![\w/.:%~])\.{0,2}/[\w.\-/]+",
        System.Text.RegularExpressions.RegexOptions.None, Timeout);

    /// <summary>What the step's words hold that its code doesn't: a %variable%, a quoted literal — and what the
    /// code writes that the words don't: a variable, a text. (A number is <see cref="Unwritten"/>'s: words can
    /// give it without digits.) Read after the code dropped what it didn't need to write, so a default left out
    /// doesn't count.</summary>
    public async System.Threading.Tasks.Task<List<string>> Cover(global::app.actor.context.@this context)
    {
        var writer = new global::app.goal.step.action.formal.Writer(context);
        await Code.Output(writer);
        var answer = writer.ToString();
        var problems = new List<string>();
        // the step's words and its code, each read for its variables — a variable is the same one whatever its case, as
        // variables compare
        var step = new global::app.type.item.variable.parser.@this(Text, context.App.type.list);
        var code = new global::app.type.item.variable.parser.@this(answer, context.App.type.list);
        // each with those written inside its path: the answer says %name% in %!db.table[%name%].on.insert% too
        var said = step.Variable.SelectMany(Written).Distinct().ToList();
        var answered = code.Variable.SelectMany(Written).Distinct().ToList();
        // whether one of the code's variables names v — v itself, or a path through the app's variables that selects it
        async System.Threading.Tasks.Task<bool> Named(global::app.type.item.variable.@this v)
        {
            foreach (var a in answered)
                if (await a.Names(v, context)) return true;
            return false;
        }
        // each of the step's variables not named is told as the step writes it, to be copied exactly, beside the answer's
        // own when it wrote one the step's variables say was meant to be this one
        foreach (var v in step.Variable.Distinct())
        {
            if (await Named(v)) continue;
            // the parser answers which of the step's variables an answer's starts most like, as its text
            problems.Add(answered.Where(a => !said.Contains(a))
                    .FirstOrDefault(a => global::app.type.item.variable.list.@this.Comparer.Equals(step.Nearest(a.Text), v.Text)) is { } near
                ? $"step {Index}: {v.Text} is in the step but not in your answer: the step writes `{v.Text}`; your answer has `{near.Text}` — copy it exactly"
                : $"step {Index}: {v.Text} is in the step but not in your answer: copy it exactly");
        }
        // and the other way: a variable the answer names that the step's words don't is invented — a
        // system variable (%!data%, %!error%) excepted
        foreach (var v in answered)
            if (v.Code.Root.IsProgram && !said.Contains(v)) problems.Add($"step {Index}: {v.Text} isn't in the step — use only the step's variables");
        // a %!…% the answer names that names nothing — no binding, shortcut, app member or module (%!photo.png%) —
        // reads nothing at run
        foreach (var v in answered)
            if (!await v.Code.Root.Names(context))
                problems.Add($"step {Index}: {v.Text} names nothing plang has — a %!…% reads one of its own: %!data% (the last answer), a shortcut (%!goal%, %!step%, %!error%), %!app…%, or a module's (%!llm.setting.cache%)");
        // %!data% first in a block holds what came before the block, which the step meant only when it names it itself; a
        // step indented deeper than the one before it is a block's first
        var block = Index > 0 && Goal[Index - 1] is { } before && Line.Indent > before.Line.Indent;
        if (Code.Unanswered(block).FirstOrDefault(first => !step.Variable.Any(v =>
                string.Equals(v.Code.Root.Name, first.Code.Root.Name, System.StringComparison.OrdinalIgnoreCase))) is { } unanswered)
            problems.Add($"step {Index}: {unanswered.Text} is read by the first action of a block, where nothing has answered yet: write the value the step names there. A value is one literal or one variable; a calculation (`%x% + 1`) is an action of its own before the set, whose %!data% the set then keeps");
        // a quoted literal is held by one of the answer's values — each asked, as it answers for itself (a separator
        // named comma holds ","), never the line's own syntax (`Left=%oldHash%` holds no "= %oldHash%"). An answer that
        // doubles a literal's backslashes (\\n for the step's \n) holds a backslash, not what the step says — told so,
        // so the retry writes it as the step does
        var values = Values(Code.Items(), context);
        foreach (var l in Literal.Matches(Text).Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Distinct())
            if (l.Length > 0 && !await Said(l))
                problems.Add(l.Contains('\\') && (answer.Contains(l.Replace("\\", "\\\\")) || await Held(l.Replace("\\", "\\\\")))
                    ? $"step {Index}: \"{l}\" is in the step, and your answer doubles its backslashes — write each escape as the step does"
                    : $"step {Index}: \"{l}\" is in the step but not in your answer: copy it exactly");
        // a path the step writes bare is one of its markers as a quoted literal is: held by one of the answer's values
        foreach (var p in BarePath.Matches(Quoted.Replace(Text, "")).Select(m => m.Value.TrimEnd('.')).Distinct())
            if (p.Length > 1 && !await Held(p))
                problems.Add($"step {Index}: {p} is in the step but not in your answer: copy it exactly");
        // a number the step writes as digits is one of its markers: an answer without it dropped what the step
        // says (`if %n% is 0` answered with no Right). Present when the digits stand in the answer on their own,
        // not inside a larger number — a duration's PT5S holds the step's 5 — or held by one of the answer's values as it
        // answers for itself (`sleep 1000 ms` answered 1s: the duration is 1000 milliseconds).
        foreach (var n in Number.Matches(Quoted.Replace(Text, "")).Select(m => m.Value).Distinct())
            if (!System.Text.RegularExpressions.Regex.IsMatch(answer,$@"(?<![\d.]){System.Text.RegularExpressions.Regex.Escape(n)}(?![\d.]|\.\d)",
                    System.Text.RegularExpressions.RegexOptions.None, Timeout)
                && !await Counted((global::app.type.item.number.@this)double.Parse(n, System.Globalization.CultureInfo.InvariantCulture)))
                problems.Add($"step {Index}: {n} is in the step but not in your answer: give it to the action that needs it");
        // and a text the answer writes that the step's words don't hold is invented (channel="X" on a
        // step that names no X) — a choice's option, a number and a dict's keys are not texts. The step's
        // own quoted literals are read as it MEANS them, not as raw text: a double-quoted literal decoded
        // as the answer's values are (so an escaped-quote json literal `"{\"port\":8080}"` means, and holds,
        // the value `{"port":8080}`), a single-quoted one as written.
        var literals = new List<string>();
        foreach (System.Text.RegularExpressions.Match m in Quoted.Matches(Text))
            if (await Meant(m.Value, context) is { } s) literals.Add(s);
        foreach (System.Text.RegularExpressions.Match m in Literal.Matches(Text))
            if (m.Groups[2].Success)
            {
                literals.Add(m.Groups[2].Value);
                if (await Meant(Formal(m.Groups[2].Value), context) is { } s) literals.Add(s);
            }
        // A text with variables in it is judged by what stands between them, since they are checked above; one that holds
        // none is judged whole, a plain % in it as the step writes one. A name is judged whole, and as words of its own: the
        // step's `database` doesn't say `data`.
        foreach (var (text, isTemplate, isName) in (await Texts(Code.Items(), context)).Distinct())
            foreach (var t in (isTemplate ? Between(text) : [text]).Distinct())
                if (t.Length > 0 && (isName ? !Names(t) : !Text.Contains(t, System.StringComparison.OrdinalIgnoreCase)
                    && (isTemplate || !Text.Contains(t.Replace("%", "\\%"), System.StringComparison.OrdinalIgnoreCase))
                    && !literals.Any(l => l.Contains(t, System.StringComparison.OrdinalIgnoreCase))))
                    problems.Add($"step {Index}: your answer writes \"{t}\"{(t == text ? "" : $" in \"{text}\"")}, which the step doesn't — leave out what the step doesn't give");
        return problems;

        // `variable`, and those written inside its path: in brackets or among a method's values, and in a text there, which
        // may be a name that is written with them (["users/%user.id%"])
        IEnumerable<global::app.type.item.variable.@this> Written(global::app.type.item.variable.@this variable)
            => variable.Code.Items().SelectMany(hop => hop.Inside
                    .Concat(new global::app.type.item.variable.parser.@this(hop.Text, context.App.type.list).Variable))
                .Distinct().SelectMany(Written).Prepend(variable);

        // Whether the step's words have `name` as a name of its own. A letter, digit or _ of any language beside it makes it a
        // piece of another word, a / a piece of a longer name (shop/main), and a % a piece of a variable (%data%).
        bool Names(string name) => System.Text.RegularExpressions.Regex.IsMatch(Text,
            $@"(?<![\w/%]){System.Text.RegularExpressions.Regex.Escape(name)}(?![\w/%])",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant, Timeout);

        // the pieces of `text` before, between and after its variables; all of it when it has none
        IEnumerable<string> Between(string text)
        {
            var from = 0;
            var parser = new global::app.type.item.variable.parser.@this(text, context.App.type.list);
            for (var at = text.IndexOf('%'); at >= 0; at = text.IndexOf('%', at + 1))
            {
                if (parser.Read(at) is not { } v) continue;
                yield return text[from..at];
                from = at + v.Text.Length;
                at = from - 1;
            }
            yield return text[from..];
        }

        // a text as formal quotes it
        string Formal(string text)
        {
            var quoted = new global::app.goal.step.action.formal.Writer(context);
            quoted.String(text);
            return quoted.ToString();
        }

        // Whether the answer says what the step quotes. One with a \% and no variable is held as it is meant, and is not
        // said by an answer that doubles the \ it starts with: that text holds a \ the step's doesn't.
        async System.Threading.Tasks.Task<bool> Said(string literal)
        {
            if (!literal.Contains("\\%")
                || new global::app.type.item.variable.parser.@this(literal, context.App.type.list).Variable.Count > 0
                || (await Meant($"\"{literal}\"", context) ?? await Meant(Formal(literal), context)) is not { } meant)
                return await Held(literal);
            var isDoubled = literal.StartsWith('\\') && answer.Contains("\\" + literal) && !Text.Contains("\\" + literal);
            return !isDoubled && await Held(meant);
        }

        async System.Threading.Tasks.Task<bool> Held(string quoted)
        {
            foreach (var value in values)
                if (await value.Holds(quoted, context)) return true;
            return false;
        }

        async System.Threading.Tasks.Task<bool> Counted(global::app.type.item.number.@this number)
        {
            foreach (var value in values)
                if (await value.Holds(number, context)) return true;
            return false;
        }
    }

    /// <summary>The numbers the code writes that the step's words don't write as digits, each with the action and
    /// property writing it — a value the words may give in any language ("retry once"), or an invented one. Only
    /// digits are read: whether the words give it is the decider's to say (<see cref="question.number.@this"/>).
    /// <paramref name="line"/> is the code as the answer writes it.</summary>
    public async System.Threading.Tasks.Task<List<question.number.@this>> Unwritten(string line, global::app.actor.context.@this context)
    {
        var said = Number.Matches(Text).Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();
        // only a number the answer's own text writes is the answer's: a member its type filled by default (a record's
        // other fields) is no number it wrote
        var answered = Number.Matches(Quoted.Replace(line, "")).Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();
        var numbers = new List<question.number.@this>();
        await Walk(Code.Items());
        return numbers.Distinct().ToList();

        async System.Threading.Tasks.Task Walk(IEnumerable<global::app.goal.step.action.@this> actions)
        {
            foreach (var a in actions)
            {
                foreach (var p in a.Property)
                {
                    if (p.Value is null || p.Value is global::app.goal.step.action.@this or global::app.goal.step.action.list.@this) continue;
                    var writer = new global::app.goal.step.action.formal.Writer(context);
                    await p.Value.Output(writer);
                    foreach (var n in Number.Matches(Quoted.Replace(writer.ToString(), "")).Select(m => m.Value))
                        if (double.Parse(n, System.Globalization.CultureInfo.InvariantCulture) is var number
                            && !said.Contains(number) && answered.Contains(number))
                            numbers.Add(new question.number.@this(Index, $"{a.Module.Name}.{a.Name}", p.Name, n, Text, line));
                }
                await Walk(a.Action.Select(held => held.Action));
                foreach (var child in a.Child.Items()) await Walk(child.Code.Items());
            }
        }
    }

    // Every value the built program holds (an action held as a value is walked as an action): the actions' properties,
    // their default rows — those frozen already and those the build will freeze (`100` for a Max that defaults to 100
    // is in the .pr, and won't drift) — the actions they hold, their bodies. Only what a step literal is held by reads
    // these; the invented-text check reads the answer's own texts alone.
    private List<global::app.type.item.@this> Values(IEnumerable<global::app.goal.step.action.@this> actions,
        global::app.actor.context.@this context)
    {
        var values = new List<global::app.type.item.@this>();
        foreach (var a in actions)
        {
            values.AddRange(Values(a.Action.Select(held => held.Action), context));
            foreach (var p in a.Property.Concat(a.Default).Concat(a.Unfrozen(context)))
                if (p.Value is not (null or global::app.goal.step.action.@this or global::app.goal.step.action.list.@this))
                    values.Add(p.Value);
            foreach (var child in a.Child.Items()) values.AddRange(Values(child.Code.Items(), context));
        }
        return values;
    }

    // Every text property value the code writes, as written (its own Store writer — a template is not
    // rendered), and every name it writes (a data source's; a variable is checked by itself): the actions (their clauses
    // among them), the actions they hold (a callback, a recovery), their bodies. One a step may give in other words
    // (property.IsImplied) is left out: it is no invention.
    private async System.Threading.Tasks.Task<List<(string Text, bool IsTemplate, bool IsName)>> Texts(
        IEnumerable<global::app.goal.step.action.@this> actions, global::app.actor.context.@this context)
    {
        var texts = new List<(string, bool, bool)>();
        foreach (var a in actions)
        {
            texts.AddRange(await Texts(a.Action.Select(held => held.Action), context));
            foreach (var p in a.Property)
            {
                var isName = p.Value is global::app.type.item.variable.IName and not global::app.type.item.variable.@this;
                if (p.Type?.Name != "text" && !isName || p.Value is null || a.Module[a.Name]?.Property[p.Name] is { IsImplied: true }) continue;
                var writer = new global::app.goal.step.action.formal.Writer(context);
                await p.Value.Output(writer);
                if (await Meant(writer.ToString(), context) is { } s) texts.Add((s, p.Value.HasVariable, isName));
            }
            foreach (var child in a.Child.Items()) texts.AddRange(await Texts(child.Code.Items(), context));
        }
        return texts;
    }

    // A double-quoted literal as it means it ("{\"port\":8080}" means {"port":8080}, "50\% off" means 50% off), read by
    // formal's reader as a set's text — the way the answer's values are read. One that holds a variable is as it was
    // written; null when it is no quoted literal (a malformed escape answers so, never throws).
    private async System.Threading.Tasks.Task<string?> Meant(string quoted, global::app.actor.context.@this context)
    {
        if (!quoted.StartsWith('"')) return null;
        var read = await new global::app.goal.step.action.formal.Reader(this, context.App.module)
            .Read($"variable.set(Name=%x%, Value: text = {quoted})", context);
        if (!read.Success || read.Peek() is not global::app.goal.step.action.list.@this code) return null;
        return code.Items().First()["Value"]?.Value?.RawText;
    }
}
