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
	/// called once both streams are read to the end, with the exit code.
	/// Every running process is listed here, so a drain and the end of the app stop them.
	/// </summary>
	// Not IDisposable: a process handed to a goal as %process% must not end when that goal ends. The goal that
	// starts a process decides how long it lives, through CloseAtGoalEnd.
	public sealed class PlangProcess : PLang.Models.ILiveValue
	{
		private static readonly ConcurrentDictionary<int, PlangProcess> running = new();
		private static int processExitHooked;

		private readonly StringBuilder output = new();
		private readonly StringBuilder error = new();
		private readonly object gate = new();
		private object? parsedOutput;
		private readonly SemaphoreSlim writeGate = new(1, 1);

		[JsonIgnore]
		public Process Process { get; }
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

		public PlangProcess(ProcessStartInfo startInfo, string name)
		{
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
		/// Starts the program. onLine and onErrorLine are awaited for each line before the next line of the same stream
		/// is read, so no line is lost or reordered; onExit gets the exit code after both streams have ended.
		/// </summary>
		public void Start(Func<string, Task>? onLine, Func<string, Task>? onErrorLine, Func<int, Task>? onExit)
		{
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
				}
				if (onExit != null) await onExit(ExitCode ?? -1);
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
			await writeGate.WaitAsync();
			try
			{
				await Process.StandardInput.WriteAsync(text);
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
			await writeGate.WaitAsync();
			try
			{
				if (!string.IsNullOrEmpty(input))
				{
					await Process.StandardInput.WriteAsync(input);
					await Process.StandardInput.FlushAsync();
				}
				Process.StandardInput.Close();
			}
			catch (IOException)
			{
			}
			finally
			{
				writeGate.Release();
			}
		}

		/// <summary>Ends the program and every process it started. Does nothing when it has already exited.</summary>
		public void Stop()
		{
			try
			{
				if (!Process.HasExited) Process.Kill(entireProcessTree: true);
			}
			catch (InvalidOperationException) { }
		}

		/// <summary>A handle for the call stack: the process is stopped when the goal that started it ends.</summary>
		public IDisposable CloseAtGoalEnd() => new GoalEnd(this);

		private sealed class GoalEnd(PlangProcess process) : IDisposable
		{
			public void Dispose() => process.Stop();
		}

		/// <summary>Stops every running process; returns how many were stopped.</summary>
		public static int StopAll()
		{
			int count = 0;
			foreach (var process in running.Values)
			{
				process.Stop();
				count++;
			}
			return count;
		}

		private static void HookProcessExit()
		{
			if (Interlocked.Exchange(ref processExitHooked, 1) == 1) return;
			AppDomain.CurrentDomain.ProcessExit += (_, _) => StopAll();
		}

		public override string ToString() => $"process {Name} ({Id}){(IsRunning ? "" : $", exited {ExitCode}")}";
	}
}
