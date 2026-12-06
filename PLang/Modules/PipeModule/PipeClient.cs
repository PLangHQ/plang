using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;

namespace PLang.Modules.PipeModule
{
	/// <summary>
	/// Calls an app that listens on a named pipe on this machine: writes one request line and reads the answer line.
	/// </summary>
	public static class PipeClient
	{
		/// <summary>
		/// request makes the request line; it gets the reply pipe (Linux/macOS), null on Windows where the answer comes back on
		/// the same connection. Throws IOException when nobody listens, TimeoutException when no answer comes in time.
		/// </summary>
		public static Task<string> Call(string address, Func<string?, string> request, TimeSpan timeout)
		{
			if (OperatingSystem.IsWindows()) return CallWindows(address, request(null), timeout);
			return CallFifo(address, request, timeout);
		}

		[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
		private static async Task<string> CallFifo(string path, Func<string?, string> request, TimeSpan timeout)
		{
			if (!File.Exists(path)) throw new IOException($"Nobody listens on the named pipe {path}");
			string reply = Path.Join(path + FifoListener.ReplyFolderSuffix, Guid.NewGuid().ToString("N"));
			FifoListener.MakePipe(reply);
			try
			{
				GiveToOwnerOf(path, reply);
				// Read and write: opening it does not wait for the app, and a timeout can wake the read below.
				using var replyStream = new FileStream(File.OpenHandle(reply, FileMode.Open, FileAccess.ReadWrite), FileAccess.ReadWrite, 1);
				using var reader = new StreamReader(replyStream, new UTF8Encoding(false), false, 4096, leaveOpen: true);
				var answer = Task.Run(() => reader.ReadLine());

				await Send(path, request(reply), timeout);

				if (await Task.WhenAny(answer, Task.Delay(timeout)) != answer)
				{
					try { replyStream.Write("\n"u8); } catch { }
					throw new TimeoutException($"No answer from the named pipe {path} within {timeout.TotalSeconds} seconds");
				}
				return await answer ?? throw new IOException($"The named pipe {path} closed without an answer");
			}
			finally
			{
				try { File.Delete(reply); } catch { }
			}
		}

		/// <summary>
		/// The app answers by writing to the reply pipe, which this caller made. When the caller is root and the pipe it calls
		/// belongs to another user, the reply pipe is given to that user (mode stays 600), or the app could not write its
		/// answer. Any other caller cannot give a file away, so nothing changes for it.
		/// </summary>
		[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
		private static void GiveToOwnerOf(string path, string reply)
		{
			if (geteuid() != 0) return;
			try
			{
				var start = new System.Diagnostics.ProcessStartInfo("stat") { RedirectStandardOutput = true, UseShellExecute = false };
				start.ArgumentList.Add(OperatingSystem.IsMacOS() ? "-f" : "-c");
				start.ArgumentList.Add("%u %g");
				start.ArgumentList.Add(path);
				using var process = System.Diagnostics.Process.Start(start)!;
				var ids = process.StandardOutput.ReadToEnd().Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
				process.WaitForExit();
				if (process.ExitCode != 0 || ids.Length != 2) return;
				if (uint.TryParse(ids[0], out var owner) && uint.TryParse(ids[1], out var group) && owner != 0) chown(reply, owner, group);
			}
			catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
			{
				// Without the stat program the pipe stays as it is made, which works for a listener of the same user.
			}
		}

		[DllImport("libc")]
		private static extern uint geteuid();

		[DllImport("libc", SetLastError = true)]
		private static extern int chown(string path, uint owner, uint group);

		/// <summary>
		/// Opening a pipe for writing waits until it has a reader. A pipe file left by an app that was killed has none: opened
		/// without waiting, it answers ENXIO at once, and nobody listens. When the app goes away between that and the open
		/// below, the open waits until the timeout; then its read end is opened here, which lets that open return.
		/// </summary>
		[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
		private static async Task Send(string path, string line, TimeSpan timeout)
		{
			int probe = open(path, WriteOnly | (OperatingSystem.IsMacOS() ? MacNonBlock : LinuxNonBlock));
			if (probe < 0)
			{
				int error = Marshal.GetLastPInvokeError();
				if (error == NoReader) throw new IOException($"Nobody listens on the named pipe {path}");
				throw new IOException($"The named pipe {path} could not be opened: {Marshal.GetPInvokeErrorMessage(error)}");
			}
			close(probe);

			var opening = Task.Run(() => File.OpenHandle(path, FileMode.Open, FileAccess.Write));
			if (await Task.WhenAny(opening, Task.Delay(timeout)) != opening)
			{
				try
				{
					using var readEnd = File.OpenHandle(path, FileMode.Open, FileAccess.Read);
					(await opening).Dispose();
				}
				catch { }
				throw new IOException($"Nobody listens on the named pipe {path}");
			}
			using var handle = await opening;
			using var pipe = new FileStream(handle, FileAccess.Write, 1);
			if (pipe.CanSeek) throw new IOException($"{path} is a file, not a named pipe");
			// One write: a line under 4 KB is not mixed with lines other callers write at the same time.
			await pipe.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"));
		}

		private const int WriteOnly = 1;
		private const int LinuxNonBlock = 0x800;
		private const int MacNonBlock = 0x4;
		/// <summary>ENXIO: a pipe opened for writing without waiting has no reader.</summary>
		private const int NoReader = 6;

		[DllImport("libc", SetLastError = true)]
		private static extern int open(string path, int flags);

		[DllImport("libc")]
		private static extern int close(int fd);

		[System.Runtime.Versioning.SupportedOSPlatform("windows")]
		private static async Task<string> CallWindows(string name, string line, TimeSpan timeout)
		{
			using var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
			using var cancel = new CancellationTokenSource(timeout);
			try
			{
				await pipe.ConnectAsync(cancel.Token);
			}
			catch (OperationCanceledException)
			{
				throw new IOException($"Nobody listens on the named pipe {name}");
			}
			await pipe.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"), cancel.Token);
			await pipe.FlushAsync(cancel.Token);
			using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
			try
			{
				return await reader.ReadLineAsync(cancel.Token) ?? throw new IOException($"The named pipe {name} closed without an answer");
			}
			catch (OperationCanceledException)
			{
				throw new TimeoutException($"No answer from the named pipe {name} within {timeout.TotalSeconds} seconds");
			}
		}
	}
}
