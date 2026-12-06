using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Utils;
using System.Collections.Concurrent;

namespace PLang.Modules.TerminalModule
{
	/// <summary>
	/// A call from the other side: the goal to run and its parameters.
	/// </summary>
	public record ChannelRequest(string Goal, Dictionary<string, object?> Parameters);

	/// <summary>
	/// Two plang apps that are parent and child call each other's goals over the standard input and output of the
	/// child. A line of the conversation starts with the marker character (0x1E) and holds one json object:
	/// a call {"id", "goal", "parameters"} and its answer {"id", "result"} or {"id", "error", "key", "status"}.
	/// Every other line is ordinary output or input, as without a channel. Calls run at the same time; the id pairs an
	/// answer with its call.
	/// </summary>
	public sealed class ProcessChannel : IDisposable
	{
		public const char Marker = '\u001e';

		private readonly Func<string, Task> send;
		private readonly ConcurrentDictionary<string, TaskCompletionSource<JObject>> pending = new();
		private volatile bool closed;

		/// <summary>Runs a call that came in. Null: this side takes no calls and declines them.</summary>
		public Func<ChannelRequest, Task<(object?, IError?)>>? OnRequest { get; set; }

		/// <param name="send">Writes one line to the other side.</param>
		public ProcessChannel(Func<string, Task> send)
		{
			this.send = send;
		}

		public static bool IsChannelLine(string line) => line.Length > 0 && line[0] == Marker;

		/// <summary>Takes one line that starts with the marker: a call to run, or the answer to a call of this side.</summary>
		public Task Receive(string line)
		{
			JObject message;
			try { message = JObject.Parse(line.Substring(1)); }
			catch (JsonException) { return Task.CompletedTask; }

			string? id = message["id"]?.ToString();
			if (string.IsNullOrEmpty(id)) return Task.CompletedTask;

			if (message["goal"] == null)
			{
				if (pending.TryRemove(id, out var waiting)) waiting.TrySetResult(message);
				return Task.CompletedTask;
			}

			// Run on its own, so the reader goes on with the next line while the goal runs.
			_ = Task.Run(() => Answer(id, message));
			return Task.CompletedTask;
		}

		private async Task Answer(string id, JObject message)
		{
			var answer = new JObject { ["id"] = id };
			try
			{
				var goalName = message["goal"]!.ToString().Trim();
				var parameters = (message["parameters"] as JObject)?.ToObject<Dictionary<string, object?>>() ?? new Dictionary<string, object?>();
				if (string.IsNullOrEmpty(goalName))
				{
					Failed(answer, "No goal in the call: {\"id\", \"goal\", \"parameters\"}", null, 400);
				}
				else if (OnRequest == null)
				{
					Failed(answer, "Declined: this side takes no calls. Add `on incoming call X` to the step that started the other side", null, 403);
				}
				else
				{
					var (value, error) = await OnRequest(new ChannelRequest(goalName, parameters));
					if (error != null) Failed(answer, error.Message, error.Key, error.StatusCode);
					else answer["result"] = value == null ? JValue.CreateNull() : JToken.FromObject(value);
				}
			}
			catch (Exception ex)
			{
				Failed(answer, ex.Message, null, 500);
			}

			try { await send(Marker + answer.ToString(Formatting.None)); }
			catch (Exception ex) when (ex is IOException or InvalidOperationException or ObjectDisposedException) { }
		}

		private static void Failed(JObject answer, string message, string? key, int status)
		{
			// The error leaves the app, so sensitive values in it are hidden as in every other error that leaves a step.
			answer["error"] = SensitiveValues.Redact(message);
			answer["key"] = key;
			answer["status"] = status;
		}

		/// <summary>Asks the other side to run a goal and waits for what it returns.</summary>
		public async Task<(object?, IError?)> Call(string goalName, Dictionary<string, object?>? parameters, int timeoutInSeconds,
			Building.Model.GoalStep? step, BaseBuilder.IGenericFunction? function)
		{
			if (closed) return (null, new ProgramError("The other side of the channel has ended", step, function, Key: "ProcessEnded", StatusCode: 503));

			var id = Guid.NewGuid().ToString("N");
			var waiting = new TaskCompletionSource<JObject>(TaskCreationOptions.RunContinuationsAsynchronously);
			pending[id] = waiting;

			var call = new JObject
			{
				["id"] = id,
				["goal"] = goalName,
				["parameters"] = parameters == null ? new JObject() : JObject.FromObject(parameters)
			};
			try
			{
				await send(Marker + call.ToString(Formatting.None));
			}
			catch (Exception ex) when (ex is IOException or InvalidOperationException or ObjectDisposedException)
			{
				pending.TryRemove(id, out _);
				return (null, new ProgramError("The other side of the channel has ended: " + ex.Message, step, function, Key: "ProcessEnded", StatusCode: 503));
			}

			var finished = await Task.WhenAny(waiting.Task, Task.Delay(TimeSpan.FromSeconds(timeoutInSeconds)));
			if (finished != waiting.Task)
			{
				pending.TryRemove(id, out _);
				return (null, new ProgramError($"No answer to {goalName} in {timeoutInSeconds} seconds", step, function, Key: "ProcessTimeout", StatusCode: 504));
			}

			var answer = await waiting.Task;
			if (answer["closed"] != null)
			{
				return (null, new ProgramError("The other side of the channel ended before it answered", step, function, Key: "ProcessEnded", StatusCode: 503));
			}
			if (answer["error"] != null)
			{
				string? key = answer["key"]?.ToString();
				return (null, new ProgramError(answer["error"]!.ToString(), step, function,
					Key: string.IsNullOrEmpty(key) ? "ProgramError" : key, StatusCode: answer["status"]?.Value<int>() ?? 500));
			}
			var result = answer["result"];
			return (result is JValue value ? value.Value : result, null);
		}

		/// <summary>The other side has ended: calls waiting for an answer fail at once, and new calls fail.</summary>
		public void Dispose()
		{
			closed = true;
			foreach (var id in pending.Keys.ToList())
			{
				if (pending.TryRemove(id, out var waiting)) waiting.TrySetResult(new JObject { ["id"] = id, ["closed"] = true });
			}
		}
	}
}
