namespace app.module;

/// <summary>
/// An action that changes what the build knows of a goal's variables. At build, the goal is walked
/// over a scratch store (<c>goal.step.list.Scope</c>): no action runs, and each one leaves its
/// return's empty value as <c>%!data%</c> — except an IScope action, which makes its own change to
/// its context's store (the scratch one) instead: variable.set binds its name, loop.foreach binds its
/// item, llm.query leaves the type its schema says. What it can't know, it leaves out — an unknown variable is never
/// guessed.
/// </summary>
public interface IScope
{
    /// <summary>Its change to what is known; answers why the step can't be built (a schema's file that isn't there), null
    /// when nothing is wrong.</summary>
    System.Threading.Tasks.Task<global::app.error.@this?> Scope();
}
