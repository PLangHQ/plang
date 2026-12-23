using app.module.build.code;
using Goal = app.goal.@this;

namespace app.module.build;

/// <summary>
/// Reads the stage-3 answer into the goal's steps: one line per step in formal, each read, checked and
/// taken as that step's code (goal.step.list.Read). It answers the questions left for the decider
/// (goal.step.question), an empty list when there are none; their steps stay open until the answer is matched again
/// with <see cref="Confirmed"/>. An error means refused: the steps it refuses stay open, and the error names
/// them and every problem at once; a retry answers only those steps, and the others keep their code.
/// </summary>
[Action("match")]
public partial class match : IContext
{
    [IsNotNull]
    public partial data.@this<Goal> Goal { get; init; }

    /// <summary>The stage-3 answer: one line per step, <c>[i] module.action(Name=value); …</c>.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.text.@this> Answer { get; init; }

    /// <summary>The decider's answers to the questions a first match left: a yes/no each, by its id. What an answer
    /// means is the question's own to say; one with no answer is refused.</summary>
    public partial data.@this<global::app.type.item.dict.@this>? Confirmed { get; init; }

    [Code]
    public partial IBuilder Builder { get; }

    public async Task<data.@this<global::app.type.item.list.@this>> Start() => await Builder.Match(this);
}
