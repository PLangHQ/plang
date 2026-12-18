using app.module.code;

namespace app.module.llm.code;

/// <summary>
/// LLM provider interface. The provider owns the full lifecycle:
/// format messages, call API, handle tool loop, return result.
/// Swappable via app.Code.
/// </summary>
public interface ILlm : ICode
{
    // Polymorphic — response shape depends on Schema/tool config (raw string,
    // structured object, tool-call object). The action declares Data<object>;
    // every implementation must match.
    // A provider shows each request and its response to the app's debugger when the run debugs
    // (context.App.debug?.Request / Response), at the moment it holds them.
    Task<data.@this> Query(query action);
}
