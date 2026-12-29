namespace app.module.output;

/// <summary>
/// A pending ask — the question went out and its answer comes later: the goal suspends on it (an
/// <see cref="global::app.IExitsGoal"/>, so the step loop short-circuits), and the snapshot on its Data resumes the
/// goal once the user replies (a message channel). An answered ask is never an Ask: it is the answer itself.
/// </summary>
[global::app.Attributes.PlangType("ask")]
public sealed class Ask : global::app.type.item.@this, global::app.type.item.ICreate<Ask>, global::app.IExitsGoal
{
    /// <summary>A pending ask, born holding <paramref name="type"/> — the app's <c>ask</c>.</summary>
    public Ask(global::app.type.@this type) : base(type) { }

    /// <summary>What is asked, as the asker resolved it — what a program reading this plang shows the person. It is only
    /// shown, so it is held as the value it is and shows itself (a text with a secret in it, masked).</summary>
    [global::app.Out] public global::app.type.item.@this? Question { get; init; }

    /// <summary>This goal's own ask, waiting for its answer — the one a message channel suspends the goal on. An
    /// ask that arrived from another plang (its question, read as Data) is something to answer, not a reason to
    /// stop: it flows through the goal that reads it.</summary>
    internal bool Waiting { get; init; }

    /// <summary>Stops the goal only when it is this goal's own, waiting.</summary>
    public bool ShouldExit() => Waiting;

    /// <summary>In text, an ask is its question — the line a person reads and answers.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.item.text.Writer writer)
        => Question is { } question ? question.Output(writer) : default;
}

/// <summary>
/// Asks the actor a question via the input channel, and answers with what the user answered — the user's data
/// itself (a line typed is text: <c>- ask "what is your name?", write to %name%</c> → <c>%name%</c> is "Ada").
/// Two paths:
///  - **Stateful channel** (Stream, in-process goal channel): the channel answers at once; the answer is the
///    step's result as it came.
///  - **Stateless channel** (Message / HTTP, when wired): the channel answers a pending <see cref="Ask"/> with
///    its Snapshot; the step loop suspends on it. Resume re-runs the goal; the channel pre-binds the answer under
///    <c>%!ask.answer%</c>, so the second call to output.ask answers with that, as it is.
///
/// PLang: <c>- ask user "what's your name?", write to %name%</c>
/// </summary>
[Action("ask", Cacheable = false)]
public partial class ask : IContext
{
    /// <summary>The question text shown to the user.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.text.@this> Question { get; init; }

    /// <summary>
    /// Names of variables whose current values survive into the suspend (per
    /// <c>vars:</c> annotation). Empty list = no extra state crosses the suspend.
    /// </summary>
    public partial data.@this? Variable { get; init; }

    /// <summary>Resume sentinel — variable name used to inject the answer.</summary>
    public const string AnswerVariableName = "!ask.answer";

    /// <summary>Asked secretly (<c>ask "password?" secretly</c>): the answer is sensitive — written as <c>****</c> wherever
    /// it is shown, kept whole only in plang's own store.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Sensitive { get; init; }

    // The answer is whatever the user's data is — relayed, never re-made: a bare Data, not Data<T>. Asked secretly, the
    // answer is a sensitive value of what the user wrote.
    public async Task<data.@this> Start()
    {
        // before anyone is asked: a secret that is given must be known to be one, and what is kept must be there
        var isSensitive = (await Sensitive.Value())?.IsTruthy() == true;
        await Variable.Value();
        if (!Variable.Success) return Variable;
        var answer = await Answer();
        if (!answer.Success || !answer.IsInitialized || !isSensitive
            || answer.Peek() is global::app.type.item.sensitive.@this) return answer;
        return Context.Ok(new global::app.type.item.sensitive.@this((await answer.Value())?.ToString() ?? "",
            Context.App.type.list[typeof(global::app.type.item.sensitive.@this)]));
    }

    private async Task<data.@this> Answer()
    {
        // Resume path: channel pre-bound the answer under !ask.answer.
        var answer = await new global::app.type.item.variable.@this(AnswerVariableName, Context.App.type.list).Start(Context);
        if (answer.IsInitialized)
        {
            // The sentinel rides as the "answer" property of the infra root
            // variable "!ask". Variable.Remove only takes flat keys; removing
            // the root consumes the marker. "!ask" is reserved for this use.
            await Context.Variable.Remove("!ask");
            return answer;
        }

        // Fresh path: the input channel answers — the user's data (a stream's line, a goal's result), or a pending
        // Ask with a Snapshot (a message channel), which the step loop's ShouldExit suspends on.
        // none there: the actor has no input, or its input is a goal channel running its own body
        if (Context.Actor?.Channel.Get(global::app.channel.list.@this.Input) is not { } input)
            return Context.Error(new global::app.error.@this(
                "there is no input channel to ask on — none is registered, or it is busy running its own goal",
                "NoInputChannel", 400));
        // The wait ends when the run's cancellation says so — the program's timeout on the ask, a test's, Ctrl-C.
        return await input.AskAsync(this, Context.CancellationToken);
    }
}
