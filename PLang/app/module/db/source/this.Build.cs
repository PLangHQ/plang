using app.module.db.code;
using Action = app.goal.step.action.@this;
using Goal = app.goal.@this;

namespace app.module.db.source;

// Its database as it is known before a program makes one: what the steps that set it up make of an empty one.
public sealed partial class @this
{
    /// <summary>Whether the SQL of <paramref name="action"/> can be run on what its setup goal makes, as a build looks at it; a
    /// database somebody else made says nothing of itself.</summary>
    internal async Task<bool> Fits(ISql action)
    {
        var goal = Setup != null ? await Goal() : (await App.goal.list.Setup.Goal()).Peek() as Goal;
        return goal != null && IsMade
            && await (await Schema(goal, goal.Step.Items(), action.Context)).Touch(action) is { Error: null, IsKnown: true };
    }

    /// <summary>What <paramref name="steps"/>, of <paramref name="setup"/>, make of an empty database of its kind. With no
    /// <paramref name="setup"/> somebody else made it, and what is in it isn't known.</summary>
    internal async Task<ISchema> Schema(Goal? setup, IEnumerable<Step> steps, actor.context.@this context)
        => await Database(context).Schema(setup,
            [.. steps.SelectMany(Always).Where(action => typeof(ISetup).IsAssignableFrom(action.Module.Handler(action.Name)))], context);

    /// <summary>The actions that <paramref name="step"/>, a setup's, runs each time it runs: none of a step that stands under
    /// another, which may not run.</summary>
    internal IEnumerable<Action> Always(Step step) => step.Line.Indent > 0 ? [] : step.Code.Items();
}
