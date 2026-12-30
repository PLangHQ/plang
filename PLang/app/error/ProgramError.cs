using app.actor.context;

namespace app.error;

/// <summary>
/// Error in what a step says, found when it is built.
/// Example: an llm message with nothing in it, a literal that isn't of the kind the step asks for.
/// </summary>
public class ProgramError : Error
{
    public ProgramError(string message, string key = "ProgramError", global::app.type.item.status.@this? status = null)
        : base(message, key, status) { }

    public ProgramError(string message, Step step, string key = "ProgramError", global::app.type.item.status.@this? status = null)
        : base(message, step, key, status) { }

    public ProgramError(string message, actor.context.@this context, string key = "ProgramError", global::app.type.item.status.@this? status = null)
        : base(message, context, key, status) { }
}
