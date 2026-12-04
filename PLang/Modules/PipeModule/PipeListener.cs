using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Errors;
using PLang.Utils;

namespace PLang.Modules.PipeModule
{
	/// <summary>
	/// One call that came in on the pipe, as one line of json, in one of two forms:
	/// signed: {"signature": "&lt;signed message&gt;", "payload": "{\"goal\": ..., \"params\": {...}, \"to\": \"&lt;pipe&gt;\"}", "reply": ...},
	/// unsigned: {"goal": "...", "params": {...}, "reply": "..."}.
	/// Reply is the caller's pipe to answer on (Linux/macOS). The signature is not verified here; Payload is what it signs.
	/// </summary>
	public record PipeCall(string Goal, Dictionary<string, object?> Parameters, string? Reply, string? Signature, string? Payload, string? To)
	{
		/// <summary>Null when the line is not one of the two forms.</summary>
		public static PipeCall? Parse(string line)
		{
			try
			{
				var json = JObject.Parse(line);
				string? reply = json["reply"]?.ToString();
				string? signature = json["signature"]?.ToString();
				string? payload = json["payload"]?.ToString();
				if (signature == null || payload == null) return Read(json, reply, null, null);
				return Read(JObject.Parse(payload), reply, signature, payload);
			}
			catch (JsonException)
			{
				return null;
			}
		}

		private static PipeCall Read(JObject call, string? reply, string? signature, string? payload)
		{
			string goal = call["goal"]?.ToString() ?? "";
			var parameters = (call["params"] as JObject)?.ToObject<Dictionary<string, object?>>() ?? new Dictionary<string, object?>();
			return new PipeCall(goal.Trim(), parameters, reply, signature, payload, call["to"]?.ToString());
		}
	}

	/// <summary>The one line a call is answered with: what the goal returned, or {"error", "key", "status"}.</summary>
	public static class PipeAnswer
	{
		public static string Ok(object? value) => JsonConvert.SerializeObject(value, Formatting.None);

		public static string Failed(string message, string? key, int status)
		{
			// The error leaves the app, so sensitive values in it are hidden as in every other error that leaves a step.
			return new JObject
			{
				["error"] = SensitiveValues.Redact(message),
				["key"] = key,
				["status"] = status
			}.ToString(Formatting.None);
		}

		public static string Failed(IError error) => Failed(error.Message, error.Key, error.StatusCode);

		/// <summary>The caller's side: an {"error", "key", "status"} answer is the other app's error, anything else the value.</summary>
		public static (object?, IError?) Read(string answer, Building.Model.GoalStep? step, BaseBuilder.IGenericFunction? function)
		{
			JToken token;
			try { token = JToken.Parse(answer); }
			catch (JsonException) { return (null, new Errors.Runtime.ProgramError($"The answer from the pipe is not json: {answer}", step, function)); }

			if (token is JObject error && error["error"] != null && error["status"] != null)
			{
				string? key = error["key"]?.ToString();
				return (null, new Errors.Runtime.ProgramError(error["error"]!.ToString(), step, function,
					Key: string.IsNullOrEmpty(key) ? "ProgramError" : key, StatusCode: error["status"]!.Value<int>()));
			}
			return (token is JValue value ? value.Value : token, null);
		}
	}

	/// <summary>
	/// Takes calls on a named pipe and answers each with one line. A FIFO on Linux and macOS, a named pipe on Windows.
	/// </summary>
	public abstract class PipeListener : IDisposable
	{
		/// <summary>Runs a call and returns its answer line.</summary>
		protected readonly Func<PipeCall, Task<string>> run;
		protected readonly Action<string> warn;

		protected PipeListener(Func<PipeCall, Task<string>> run, Action<string> warn)
		{
			this.run = run;
			this.warn = warn;
		}

		/// <summary>The pipe file on Linux/macOS, the pipe name on Windows.</summary>
		public abstract string Address { get; }

		/// <summary>Stops taking calls; calls in progress still answer. removeFile false leaves the pipe file for the process taking over.</summary>
		public abstract void Close(bool removeFile);

		public void Dispose() => Close(removeFile: true);
	}
}
