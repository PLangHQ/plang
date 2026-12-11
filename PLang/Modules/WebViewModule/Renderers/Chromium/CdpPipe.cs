using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace PLang.Modules.WebViewModule.Renderers.Chromium
{
	// Chromium started by this process and spoken to over its debugging pipe (null terminated json on the file descriptors
	// 3 and 4). A pipe has no port, so nothing but this process can drive the browser. It ends when the pipe closes, so it
	// never outlives the app.
	internal sealed class CdpPipe : IDisposable
	{
		private readonly Process process;

		/// <summary>The browser's process id: the shell that starts it is replaced by it.</summary>
		public int ProcessId => process.Id;
		private readonly ConcurrentDictionary<int, TaskCompletionSource<JObject>> waiting = new();
		private readonly SemaphoreSlim writing = new(1, 1);
		private readonly Queue<string> errorOutput = new();
		private int lastId;

		private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(60);

		/// <summary>method, params and session id, on the reading thread.</summary>
		public event Action<string, JObject, string?>? Event;
		public event Action? Closed;

		// .NET gives a child process stdin, stdout and stderr. sh moves the first two to 3 and 4, where Chromium expects the
		// pipe. With a user, setpriv drops to it before the browser starts.
		private const string AsItself = "exec \"$0\" \"$@\" 3<&0 4>&1 </dev/null >/dev/null";
		private const string AsUser = "exec setpriv --reuid=\"$PLANG_BROWSER_USER\" --regid=\"$(id -g \"$PLANG_BROWSER_USER\")\" --init-groups -- \"$0\" \"$@\" 3<&0 4>&1 </dev/null >/dev/null";

		private static readonly HashSet<string> ForOtherUser = ["PATH", "LANG", "LANGUAGE", "TZ", "DISPLAY", "WAYLAND_DISPLAY", "XAUTHORITY", "XDG_RUNTIME_DIR", "XDG_SESSION_TYPE", "PULSE_SERVER", "DBUS_SESSION_BUS_ADDRESS"];

		public CdpPipe(string executable, IEnumerable<string> arguments, string home, string? runAsUser)
		{
			var start = new ProcessStartInfo("/bin/sh")
			{
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false
			};
			start.ArgumentList.Add("-c");
			start.ArgumentList.Add(runAsUser == null ? AsItself : AsUser);
			start.ArgumentList.Add(executable);
			foreach (var argument in arguments) start.ArgumentList.Add(argument);
			if (runAsUser != null)
			{
				// Another user's process: it gets what a browser needs to draw and speak, nothing else the app was started
				// with, e.g. a key in an environment variable.
				foreach (var name in start.Environment.Keys.ToList())
				{
					if (!name.StartsWith("LC_", StringComparison.Ordinal) && !ForOtherUser.Contains(name)) start.Environment.Remove(name);
				}
				start.Environment["PLANG_BROWSER_USER"] = runAsUser;
			}
			start.Environment["HOME"] = home;

			process = Process.Start(start) ?? throw new RendererException($"Could not start {executable}");
			process.ErrorDataReceived += (_, e) =>
			{
				if (e.Data == null) return;
				lock (errorOutput)
				{
					errorOutput.Enqueue(e.Data);
					if (errorOutput.Count > 15) errorOutput.Dequeue();
				}
			};
			process.BeginErrorReadLine();
			_ = Task.Run(Read);
		}

		public string ErrorOutput
		{
			get { lock (errorOutput) return string.Join("\n", errorOutput); }
		}

		private async Task Read()
		{
			var stream = process.StandardOutput.BaseStream;
			var buffer = new byte[64 * 1024];
			var message = new MemoryStream();
			try
			{
				int count;
				while ((count = await stream.ReadAsync(buffer)) > 0)
				{
					int start = 0;
					for (int i = 0; i < count; i++)
					{
						if (buffer[i] != 0) continue;

						message.Write(buffer, start, i - start);
						Receive(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));
						message.SetLength(0);
						start = i + 1;
					}
					message.Write(buffer, start, count - start);
				}
			}
			catch (Exception ex) when (ex is IOException or ObjectDisposedException)
			{
				// The browser is gone, which is what the end of the loop means too.
			}

			// What the browser wrote on its way out is in ErrorOutput once the process has been waited for.
			try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5)); }
			catch (Exception ex) when (ex is TimeoutException or InvalidOperationException) { }

			foreach (var call in waiting.Values)
			{
				call.TrySetException(new RendererException($"The browser closed. {ErrorOutput}"));
			}
			Closed?.Invoke();
		}

		// Text that looks like a date stays text, a page's title or a message is passed on as it was written.
		private static readonly JsonSerializerSettings AsWritten = new() { DateParseHandling = DateParseHandling.None };

		public static JObject Parse(string text) => JsonConvert.DeserializeObject<JObject>(text, AsWritten)!;

		private void Receive(string text)
		{
			var json = Parse(text);
			var id = json["id"];
			if (id != null)
			{
				if (!waiting.TryRemove(id.Value<int>(), out var call)) return;

				var error = json["error"];
				if (error != null) call.TrySetException(new RendererException(error["message"]?.ToString() ?? error.ToString()));
				else call.TrySetResult(json["result"] as JObject ?? new JObject());
				return;
			}

			var method = json["method"]?.ToString();
			if (method != null) Event?.Invoke(method, json["params"] as JObject ?? new JObject(), json["sessionId"]?.ToString());
		}

		public async Task<JObject> Send(string method, object? parameters = null, string? sessionId = null)
		{
			var id = Interlocked.Increment(ref lastId);
			var json = new JObject { ["id"] = id, ["method"] = method };
			if (parameters != null) json["params"] = JObject.FromObject(parameters);
			if (sessionId != null) json["sessionId"] = sessionId;

			var call = new TaskCompletionSource<JObject>(TaskCreationOptions.RunContinuationsAsynchronously);
			waiting[id] = call;

			var bytes = Encoding.UTF8.GetBytes(json.ToString(Newtonsoft.Json.Formatting.None) + "\0");
			await writing.WaitAsync();
			try
			{
				await process.StandardInput.BaseStream.WriteAsync(bytes);
				await process.StandardInput.BaseStream.FlushAsync();
			}
			catch (Exception ex) when (ex is IOException or ObjectDisposedException)
			{
				waiting.TryRemove(id, out _);
				throw new RendererException($"The browser closed. {ErrorOutput}");
			}
			finally
			{
				writing.Release();
			}

			try
			{
				return await call.Task.WaitAsync(AnswerTimeout);
			}
			catch (RendererException ex)
			{
				throw new RendererException($"{method}: {ex.Message}");
			}
			catch (TimeoutException)
			{
				waiting.TryRemove(id, out _);
				throw new RendererException($"The browser did not answer {method} within {AnswerTimeout.TotalSeconds} seconds. {ErrorOutput}");
			}
		}

		public void Dispose()
		{
			try
			{
				process.StandardInput.Close();
				if (!process.WaitForExit(5000)) process.Kill(entireProcessTree: true);
			}
			catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
			{
				// Already gone.
			}
			process.Dispose();
		}
	}
}
