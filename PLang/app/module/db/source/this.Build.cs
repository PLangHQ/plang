using app.module.db.code;
using Goal = app.goal.@this;

namespace app.module.db.source;

// Its database as it is known before a program makes one: what the steps that set it up make of an empty one.
public sealed partial class @this
{
    /// <summary>Whether the SQL of <paramref name="action"/> can be run on what its setup goal makes, as a build looks at it; a
    /// database somebody else made says nothing of itself.</summary>
    internal async Task<bool> Fits(ISql action)
        => await Schema(action.Context) is { } schema && await schema.Touch(action) is { Error: null, IsKnown: true };

    /// <summary>What its setup goal makes of an empty database of its kind; null when nobody here knows, since somebody else
    /// made it, or there is no such goal.</summary>
    internal async Task<ISchema?> Schema(actor.context.@this context)
        => IsMade && (Setup != null ? await Goal() : (await App.goal.list.Setup.Goal()).Peek() as Goal) is { } goal
            ? await Schema(goal, goal.Step.Items(), context) : null;

    /// <summary>What <paramref name="steps"/>, of <paramref name="setup"/>, make of an empty database of its kind. With no
    /// <paramref name="setup"/> somebody else made it, and what is in it isn't known.</summary>
    internal async Task<ISchema> Schema(Goal? setup, IEnumerable<Step> steps, actor.context.@this context)
        => await Database(context).Schema(setup,
            [.. steps.SelectMany(step => step.Always).Where(action => typeof(ISetup).IsAssignableFrom(action.Module.Handler(action.Name)))], context);
}
