namespace app.goal.step.question.action;

/// <summary>Where the code puts an action.</summary>
public enum Place
{
    /// <summary>One of the step's own actions: its main work.</summary>
    Main,
    /// <summary>In a condition's body: what the step does when the condition holds.</summary>
    Body,
    /// <summary>In the recovery a clause runs when its action fails, or in a body there.</summary>
    Recovery,
    /// <summary>Held by another action (a callback, an event's), or in a body there. No question asks about one.</summary>
    Inside,
    /// <summary>Nowhere: the code leaves it out.</summary>
    Left,
}

/// <summary>
/// Whether a step's sentence asks for an action where its code puts it: one the decider didn't list for the step
/// (<see cref="Place.Main"/>, <see cref="Place.Body"/>, <see cref="Place.Recovery"/>), or one it was certain of that the code leaves out
/// (<see cref="Place.Left"/>).
/// </summary>
/// <param name="Place">Where the code puts it.</param>
/// <param name="Message">Why the code is refused when the answer refuses it.</param>
public sealed record @this(int Step, string Action, Place Place, string Text, string Code, string Message)
    : question.@this(Step, Action, Text, Code)
{
    public override Kind Kind => Kind.Action;

    /// <summary><c>s&lt;step&gt;_@&lt;place&gt;.&lt;module.action&gt;</c>.</summary>
    public override string Id => $"s{Step}_@{Place.ToString().ToLowerInvariant()}.{Action}";

    public override string Message { get; } = Message;

    protected override string Key => "PickDisagrees";

    // an action the code runs stands on a sure yes, since a sentence that only names it scores up to the half; one it
    // leaves out stands unless the answer leans to a yes
    protected override bool Stands(global::app.type.item.number.@this yes)
        => Place == Place.Left ? yes < (global::app.type.item.number.@this)0.5 : yes >= (global::app.type.item.number.@this)0.9;
}
