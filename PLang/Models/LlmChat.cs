using PLang.Building.Model;

namespace PLang.Models
{
	// A tool the llm may call during an agent run: a JSON schema for its arguments and the goal that
	// runs it. The arguments become the goal's parameters, the goal's return value is the tool result.
	public record AgentTool(string Name, string Description, object? Parameters, string Call);

	public record LlmToolCall(string Id, string Name, string Arguments);

	// Cost is in USD, null when the service does not tell the price.
	public record LlmUsage(long InputTokens, long OutputTokens, long CachedTokens = 0, decimal? Cost = null);

	// What a call to an llm used, written to %llmUsage% so a goal can record it: after an [llm] step, and in the goal
	// an `after each llm call` event runs.
	// Cached is true when the answer came from the local cache and nothing was billed.
	// CachedTokens is the part of InputTokens the provider billed at its cached input rate.
	// Module is who asked: llm (an [llm] step or an agent), build (the builder) or decider. App is the folder of the app
	// that made the call, or that was being built.
	public record LlmCallUsage(string Model, long InputTokens, long OutputTokens, bool Cached, long CachedTokens = 0,
		string Module = "llm", decimal? Cost = null, string? App = null);

	// One round trip: everything the service sent back, as items in the provider's own shape (so a
	// reasoning item can be handed back on the next request), plus the parsed parts the loop needs.
	public record LlmChatResult(List<object> Items, string? Text, List<LlmToolCall> ToolCalls, LlmUsage Usage);

	public class LlmChatRequest
	{
		public string? Model { get; set; }
		public string? Reasoning { get; set; }
		public IList<object> Messages { get; set; } = new List<object>();
		public List<AgentTool>? Tools { get; set; }
		public object? TextFormat { get; set; }
		public int TimeoutInSeconds { get; set; } = 600;
		public GoalStep? Step { get; set; }
	}
}
