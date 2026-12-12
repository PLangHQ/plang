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
	public record ChannelRequest(string Goal, Dictionary<string, object?> Parameters, string? Identity);

	/// <summary>
	/// Two plang apps that are parent and child call each other's goals over the standard input and output of the
	/// child. A line of the conversation starts with the marker character (0x1E) and holds one json object:
	/// a call and its answer {"id", "result"} or {"id", "error", "key", "status"}. A call is signed with the identity of
	/// the app that makes it: {"signature": &lt;signed message&gt;, "payload": "{\"id\", \"goal\", \"parameters\"}"}, and the
	/// app that takes it verifies the signature first, so the goal it asks for runs with that identity as %Identity%.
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

		/// <summary>Signs the payload of a call with this app's identity; returns the signed message as text.</summary>
		public Func<string, Task<string>>? Sign { get; set; }

		/// <summary>Verifies the signed message of a call over its payload; returns the identity that signed it, or the error.</summary>
		public Func<string, string, Task<(string? Identity, string? Error)>>? Verify { get; set; }

		/// <param name="send">Writes one line to the other side.</param>
		/// <summary>True on the channel to the app that started this one.</summary>
		public bool TellsWhereItFailed { get; init; }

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

			// A call is the signed envelope; anything else with an id is the answer to a call of this side.
			if (message["payload"] == null && message["signature"] == null)
			{
				string? answerId = message["id"]?.ToString();
				if (string.IsNullOrEmpty(answerId)) return Task.CompletedTask;
				if (message["goal"] == null)
				{
					if (pending.TryRemove(answerId, out var waiting)) waiting.TrySetResult(message);
					return Task.CompletedTask;
				}
			}

			// Run on its own, so the reader goes on with the next line while the goal runs.
			_ = Task.Run(() => Answer(message));
			return Task.CompletedTask;
		}

		private async Task Answer(JObject envelope)
		{
			var answer = new JObject { ["id"] = IdOf(envelope) };
			try
			{
				var (message, identity, declined) = await Open(envelope);
				var goalName = message?["goal"]?.ToString().Trim();
				var parameters = (message?["parameters"] as JObject)?.ToObject<Dictionary<string, object?>>() ?? new Dictionary<string, object?>();
				if (message == null)
				{
					Failed(answer, declined!, "SignatureInvalid", 401);
				}
				else if (string.IsNullOrEmpty(goalName))
				{
					Failed(answer, "No goal in the call: {\"id\", \"goal\", \"parameters\"}", null, 400);
				}
				else if (OnRequest == null)
				{
					Failed(answer, "Declined: this side takes no calls. Add `on incoming call X` to the step that started the other side", null, 403);
				}
				else
				{
					var (value, error) = await OnRequest(new ChannelRequest(goalName, parameters, identity));
					if (error != null) Failed(answer, error.Message, error.Key, error.StatusCode, TellsWhereItFailed ? WithPlace(error) : (error as Error)?.Properties);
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

		/// <summary>The id of a call, read from the envelope or its payload; only used to address a failure to the caller.</summary>
		private static string IdOf(JObject envelope)
		{
			try { return (envelope["payload"] != null ? JObject.Parse(envelope["payload"]!.ToString())["id"] : envelope["id"])?.ToString() ?? ""; }
			catch (JsonException) { return ""; }
		}

		/// <summary>
		/// Verifies the signature of a call and reads its payload. The call is declined (error text) when it is not signed,
		/// when the signature is not valid or when this side cannot verify; the goal is never run then.
		/// </summary>
		private async Task<(JObject? Call, string? Identity, string? Error)> Open(JObject envelope)
		{
			string? signature = envelope["signature"]?.ToString();
			string? payload = envelope["payload"]?.ToString();
			if (signature == null || payload == null) return (null, null, "Declined: the call is not signed");
			if (Verify == null) return (null, null, "Declined: this side cannot verify a signature");

			var (identity, error) = await Verify(signature, payload);
			if (error != null || string.IsNullOrWhiteSpace(identity)) return (null, null, "Declined: " + (error ?? "the call has no identity"));
			try { return (JObject.Parse(payload), identity, null); }
			catch (JsonException) { return (null, null, "Declined: the payload is not json"); }
		}

		/// <summary>
		/// The error's properties and where it happened: %!error.Properties.FailedGoal%, FailedFile, FailedLine and FailedStep
		/// in the app that called. Only told to the app that started this one.
		/// </summary>
		private static Dictionary<string, object?>? WithPlace(IError error)
		{
			var step = error.Step;
			var goal = error.Goal ?? step?.Goal;
			if (step == null && goal == null) return (error as Error)?.Properties;

			var properties = new Dictionary<string, object?>((error as Error)?.Properties ?? new());
			properties.TryAdd("FailedGoal", goal?.GoalName);
			properties.TryAdd("FailedFile", goal?.RelativeGoalPath);
			properties.TryAdd("FailedLine", step?.LineNumber);
			properties.TryAdd("FailedStep", step?.Text);
			return properties;
		}

		private static void Failed(JObject answer, string message, string? key, int status, Dictionary<string, object?>? properties = null)
		{
			// The error leaves the app, so sensitive values in it are hidden as in every other error that leaves a step.
			answer["error"] = SensitiveValues.Redact(message);
			answer["key"] = key;
			answer["status"] = status;
			if (properties == null || properties.Count == 0) return;

			// %!error.Properties.X% reads the same in the app that called.
			var facts = JObject.FromObject(properties);
			foreach (var text in facts.Descendants().OfType<JValue>().Where(p => p.Type == JTokenType.String).ToList())
			{
				text.Value = SensitiveValues.Redact((string?)text.Value);
			}
			answer["properties"] = facts;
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
				if (Sign == null) throw new InvalidOperationException("this side cannot sign");
				var payload = call.ToString(Formatting.None);
				var envelope = new JObject { ["signature"] = await Sign(payload), ["payload"] = payload };
				await send(Marker + envelope.ToString(Formatting.None));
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
					Key: string.IsNullOrEmpty(key) ? "ProgramError" : key, StatusCode: answer["status"]?.Value<int>() ?? 500)
				{
					Properties = (answer["properties"] as JObject)?.ToObject<Dictionary<string, object?>>()
				});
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
