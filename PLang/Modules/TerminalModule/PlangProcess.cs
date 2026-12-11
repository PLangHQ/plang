using Newtonsoft.Json;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace PLang.Modules.TerminalModule
{
	/// <summary>
	/// A program started by `terminal`. It is a value: `write to %t%` holds it, and the step's goal reads
	/// %t.output%, %t.error% and %t.exitcode% from it. While it runs, `write out %line% to %t%` writes a line to its
	/// standard input and `stop process %t%` ends it.
	/// Each line it writes is handed to the onLine/onErrorLine given to Start, one at a time and in order; onExit is
	/// called once both streams are read to the end, with the exit code, unless plang closed it (Dispose).
	/// Every running process is listed here, so a drain and the end of the app stop them.
	/// </summary>
	// Disposing it stops the program. It is disposed when the goal that owns it ends (Documentation/VariableLifetime.md).
	public sealed class PlangProcess : PLang.Models.ILiveValue, IDisposable
	{
		private static readonly ConcurrentDictionary<int, PlangProcess> running = new();
		private static int processExitHooked;
		// Set when the app drains or ends. A program that ends after that (a stop signal reaches the whole process group,
		// so it can end by itself first) does not call its onExit goal, and no new program is started.
		private static volatile bool ending;

		private readonly StringBuilder output = new();
		private readonly StringBuilder error = new();
		private readonly object gate = new();
		private object? parsedOutput;
		private readonly SemaphoreSlim writeGate = new(1, 1);
		private volatile bool closed;

		// Set for a plang app that runs inside this process (`run app`): its lines and its end are these two, not a pipe and an exit.
		private readonly Func<string, Task>? writeToApp;
		private readonly Action? stopApp;
		private static int appIds;

		/// <summary>The program's process; null for a plang app that runs inside this one.</summary>
		[JsonIgnore]
		public Process? Process { get; }
		public int Id { get; private set; }
		public string Name { get; }
		public DateTime StartedUtc { get; private set; }
		public int? ExitCode { get; private set; }
		public bool IsRunning => ExitCode == null;

		/// <summary>
		/// What the program wrote to standard output, without the line break after the last line, as in a shell's
		/// $(...). With a parse template, the parsed value. While it runs, what it has written so far.
		/// </summary>
		public object? Output
		{
			get
			{
				if (parsedOutput != null) return parsedOutput;
				lock (gate) return output.ToString().TrimEnd('\r', '\n');
			}
		}

		/// <summary>What the program wrote to standard error, and why reading its output failed when it did.</summary>
		public string Error
		{
			get { lock (gate) return error.ToString().TrimEnd('\r', '\n'); }
		}

		[JsonIgnore]
		public Task Completion { get; private set; } = Task.CompletedTask;

		/// <summary>The calls to and from the program, when it is a plang app (`call goal X in %t%`).</summary>
		[JsonIgnore]
		public ProcessChannel Channel { get; }

		public PlangProcess(ProcessStartInfo startInfo, string name)
		{
			Channel = new ProcessChannel(WriteLine);
			startInfo.RedirectStandardInput = true;
			startInfo.RedirectStandardOutput = true;
			startInfo.RedirectStandardError = true;
			startInfo.UseShellExecute = false;
			// Encoding.UTF8 carries a preamble, which Process.Start writes to the redirected stdin: a program that
			// ends first closed the pipe and Start threw "Broken pipe".
			startInfo.StandardInputEncoding = new UTF8Encoding(false);
			startInfo.StandardOutputEncoding = Encoding.UTF8;
			startInfo.StandardErrorEncoding = Encoding.UTF8;

			Process = new Process { StartInfo = startInfo };
			Name = name;
		}

		/// <summary>
		/// A plang app that runs inside this process. writeToApp takes what `write ... to %app%` and the calls to it write;
		/// stopApp ends it. It is like a program in everything a step can do with it.
		/// </summary>
		public PlangProcess(string name, Func<string, Task> writeToApp, Action stopApp)
		{
			Channel = new ProcessChannel(WriteLine);
			this.writeToApp = writeToApp;
			this.stopApp = stopApp;
			Name = name;
		}

		/// <summary>
		/// Follows the app that runs inside this process: it is running until `run` ends, whose result is the exit code.
		/// onExit gets the exit code, as for a program.
		/// </summary>
		public void StartApp(Func<Task<int>> run, Func<int, Task>? onExit)
		{
			if (ending) throw new InvalidOperationException($"The app is ending: {Name} is not started");
			Id = -Interlocked.Increment(ref appIds);
			StartedUtc = DateTime.UtcNow;
			running[Id] = this;
			HookProcessExit();

			Completion = Task.Run(async () =>
			{
				try
				{
					ExitCode = await run();
				}
				catch (Exception ex)
				{
					AddError(ex.GetType().Name + ": " + ex.Message);
					ExitCode ??= -1;
				}
				finally
				{
					running.TryRemove(Id, out _);
					Channel.Dispose();
				}
				if (onExit != null && !closed && !ending) await onExit(ExitCode ?? -1);
			});
		}

		/// <summary>
		/// Starts the program. onLine and onErrorLine are awaited for each line before the next line of the same stream
		/// is read, so no line is lost or reordered; onExit gets the exit code after both streams have ended.
		/// </summary>
		public void Start(Func<string, Task>? onLine, Func<string, Task>? onErrorLine, Func<int, Task>? onExit)
		{
			if (ending) throw new InvalidOperationException($"The app is ending: {Name} is not started");
			Process.Start();
			Id = Process.Id;
			StartedUtc = DateTime.UtcNow;
			running[Id] = this;
			HookProcessExit();

			var stdout = ReadLines(Process.StandardOutput, onLine);
			var stderr = ReadLines(Process.StandardError, onErrorLine);
			Completion = Task.Run(async () =>
			{
				try
				{
					await Task.WhenAll(stdout, stderr);
					await Process.WaitForExitAsync();
					ExitCode = Process.ExitCode;
				}
				catch (Exception ex)
				{
					AddError(ex.GetType().Name + ": " + ex.Message);
					ExitCode ??= -1;
				}
				finally
				{
					running.TryRemove(Id, out _);
					Channel.Dispose();
					// Both streams are read to the end and the exit code is kept: the OS handle is no longer needed.
					Process.Dispose();
				}
				if (onExit != null && !closed && !ending) await onExit(ExitCode ?? -1);
			});
		}

		private static async Task ReadLines(StreamReader reader, Func<string, Task>? onLine)
		{
			string? line;
			while ((line = await reader.ReadLineAsync()) != null)
			{
				if (onLine == null) continue;
				try { await onLine(line); } catch { }
			}
		}

		/// <summary>Keeps a line as part of %t.output%.</summary>
		public void AddOutput(string line)
		{
			lock (gate) output.Append(line).Append('\n');
		}

		/// <summary>Keeps a line as part of %t.error%.</summary>
		public void AddError(string line)
		{
			lock (gate) error.Append(line).Append('\n');
		}

		public void SetParsedOutput(object? value)
		{
			parsedOutput = value;
		}

		/// <summary>The last lines of standard error, for the message of a failed step.</summary>
		public string ErrorTail(int lines)
		{
			return string.Join("\n", Error.Split('\n', StringSplitOptions.RemoveEmptyEntries).TakeLast(lines).Select(l => l.TrimEnd('\r')));
		}

		/// <summary>Writes text and a line break to the program's standard input and flushes it.</summary>
		public async Task WriteLine(string text)
		{
			if (!IsRunning) throw new InvalidOperationException($"Process {Name} ({Id}) has exited with code {ExitCode}");
			if (writeToApp != null)
			{
				await writeToApp(text);
				return;
			}
			await writeGate.WaitAsync();
			try
			{
				await Process!.StandardInput.WriteAsync(text);
				await Process.StandardInput.WriteAsync('\n');
				await Process.StandardInput.FlushAsync();
			}
			finally
			{
				writeGate.Release();
			}
		}

		/// <summary>
		/// Writes the input, if any, to the program's standard input and closes it, so the program reads to its end.
		/// A program that ends before it has read everything closes the pipe; that is its choice and not an error.
		/// </summary>
		public async Task CloseInput(string? input = null)
		{
			if (writeToApp != null) return;
			await writeGate.WaitAsync();
			try
			{
				if (!string.IsNullOrEmpty(input))
				{
					await Process!.StandardInput.WriteAsync(input);
					await Process.StandardInput.FlushAsync();
				}
				Process!.StandardInput.Close();
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidOperationException)
			{
				// The program has already ended (its handle may be disposed).
			}
			finally
			{
				writeGate.Release();
			}
		}

		/// <summary>Ends the program and every process it started. Does nothing when it has already exited.</summary>
		public void Stop()
		{
			if (stopApp != null)
			{
				stopApp();
				return;
			}
			try
			{
				if (!Process!.HasExited) Process.Kill(entireProcessTree: true);
			}
			catch (InvalidOperationException) { }
		}

		/// <summary>
		/// Closes the program because plang no longer holds it: its owning goal ended, or a new value replaced it in
		/// %!app.name%. Its onExit goal is not called, so an onExit that starts a new program cannot loop.
		/// </summary>
		public void Dispose()
		{
			closed = true;
			Stop();
		}

		/// <summary>Closes every running process when the app drains or ends; returns how many were closed.</summary>
		public static int CloseAll()
		{
			ending = true;
			int count = 0;
			foreach (var process in running.Values)
			{
				process.Dispose();
				count++;
			}
			return count;
		}

		private static void HookProcessExit()
		{
			if (Interlocked.Exchange(ref processExitHooked, 1) == 1) return;
			AppDomain.CurrentDomain.ProcessExit += (_, _) => CloseAll();
		}

		public override string ToString() => $"process {Name} ({Id}){(IsRunning ? "" : $", exited {ExitCode}")}";
	}
}
