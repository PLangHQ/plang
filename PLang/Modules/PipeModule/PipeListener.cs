using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Errors;
using PLang.Utils;

namespace PLang.Modules.PipeModule
{
	/// <summary>One call that came in on the pipe: the goal to run, its parameters, and on Linux/macOS the pipe to answer on.</summary>
	public record PipeCall(string Goal, Dictionary<string, object?> Parameters, string? Reply)
	{
		/// <summary>Reads one request line: {"goal": "...", "params": {...}, "reply": "..."}. Null when the line is not one.</summary>
		public static PipeCall? Parse(string line)
		{
			JObject json;
			try { json = JObject.Parse(line); }
			catch (JsonException) { return null; }

			string goal = json["goal"]?.ToString() ?? "";
			var parameters = (json["params"] as JObject)?.ToObject<Dictionary<string, object?>>() ?? new Dictionary<string, object?>();
			return new PipeCall(goal.Trim(), parameters, json["reply"]?.ToString());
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
