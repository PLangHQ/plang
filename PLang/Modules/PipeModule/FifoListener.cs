using System.Runtime.InteropServices;
using System.Text;

namespace PLang.Modules.PipeModule
{
	/// <summary>
	/// A named pipe on Linux and macOS: a FIFO file, mode 600, so only the user running the app can call it. A caller writes
	/// one request line to it and reads the answer line from a FIFO of its own, made in the reply folder next to the pipe
	/// (`/ra.in` answers in `/ra.in.reply/`). That folder is mode 700, so only the same user can put a pipe in it.
	/// </summary>
	[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
	public sealed class FifoListener : PipeListener
	{
		public const string ReplyFolderSuffix = ".reply";
		private static readonly TimeSpan ReplyOpenTimeout = TimeSpan.FromSeconds(10);
		private const UnixFileMode PipeMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
		private const UnixFileMode ReplyFolderMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

		private readonly string path;
		private readonly string replyFolder;
		private readonly FileStream stream;
		private volatile bool closed;

		public override string Address => path;

		private FifoListener(string path, string replyFolder, FileStream stream, Func<PipeCall, Task<string>> run, Action<string> warn) : base(run, warn)
		{
			this.path = path;
			this.replyFolder = replyFolder;
			this.stream = stream;
		}

		/// <summary>
		/// Makes the pipe and its reply folder and starts reading. A pipe left by an app that stopped without removing it is
		/// made again; anything else at the path is an error, nothing there is changed.
		/// </summary>
		public static FifoListener Start(string path, Func<PipeCall, Task<string>> run, Action<string> warn)
		{
			if (Directory.Exists(path)) throw new IOException($"{path} is a folder, not a named pipe");
			if (File.Exists(path))
			{
				if (!IsPipe(path)) throw new IOException($"{path} exists and is not a named pipe. Remove it or choose another path");
				File.Delete(path);
			}
			MakePipe(path);

			string replyFolder = path + ReplyFolderSuffix;
			if (new DirectoryInfo(replyFolder).LinkTarget != null) throw new IOException($"{replyFolder} is a link; the reply folder must be a folder");
			Directory.CreateDirectory(replyFolder, ReplyFolderMode);
			File.SetUnixFileMode(replyFolder, ReplyFolderMode);

			// Read and write: the pipe then always has a writer, so the reader never sees the end when a caller closes it.
			var handle = File.OpenHandle(path, FileMode.Open, FileAccess.ReadWrite);
			var listener = new FifoListener(path, replyFolder, new FileStream(handle, FileAccess.ReadWrite, 1), run, warn);
			_ = Task.Factory.StartNew(listener.Read, TaskCreationOptions.LongRunning);
			return listener;
		}

		/// <summary>Makes a FIFO with mode 600.</summary>
		internal static void MakePipe(string path)
		{
			if (mkfifo(path, (uint)PipeMode) != 0)
			{
				throw new IOException($"Could not make the named pipe {path}: {Marshal.GetLastPInvokeErrorMessage()}");
			}
			// The mode given to mkfifo is reduced by the umask, never widened; set it so it is exactly 600.
			File.SetUnixFileMode(path, PipeMode);
		}

		/// <summary>A pipe cannot seek; a file can. Opening a pipe for read and write does not wait for another end.</summary>
		private static bool IsPipe(string path)
		{
			using var handle = File.OpenHandle(path, FileMode.Open, FileAccess.ReadWrite);
			using var file = new FileStream(handle, FileAccess.ReadWrite, 1);
			return !file.CanSeek;
		}

		private void Read()
		{
			using var reader = new StreamReader(stream, new UTF8Encoding(false), false, 4096, leaveOpen: false);
			while (!closed)
			{
				string? line;
				try { line = reader.ReadLine(); }
				catch (Exception ex)
				{
					if (!closed) warn($"named pipe {path}: {ex.Message}");
					return;
				}
				if (line == null || closed) return;
				if (string.IsNullOrWhiteSpace(line)) continue;
				_ = Task.Run(() => Serve(line));
			}
		}

		private async Task Serve(string line)
		{
			var call = PipeCall.Parse(line);
			if (call == null)
			{
				warn($"named pipe {path}: a request that is not json was ignored");
				return;
			}
			string? reply = ReplyPath(call.Reply);
			if (reply == null)
			{
				warn($"named pipe {path}: a call to {call.Goal} was not run, its reply pipe must be a pipe in {replyFolder}, it was '{call.Reply}'");
				return;
			}

			string answer;
			try { answer = await run(call); }
			catch (Exception ex) { answer = PipeAnswer.Failed(ex.Message, null, 500); }
			await Answer(reply, answer);
		}

		/// <summary>The caller's reply pipe: a file directly in the reply folder, not a link. Null when it is anything else.</summary>
		private string? ReplyPath(string? reply)
		{
			if (string.IsNullOrWhiteSpace(reply) || !Path.IsPathRooted(reply)) return null;
			string full = Path.GetFullPath(reply);
			if (!string.Equals(Path.GetDirectoryName(full), replyFolder, StringComparison.Ordinal)) return null;
			var file = new FileInfo(full);
			if (!file.Exists || file.LinkTarget != null) return null;
			return full;
		}

		/// <summary>
		/// Writes the answer line to the caller's pipe. Opening a pipe for writing waits until the caller reads it; a caller
		/// that died never does, so after the timeout the read end is opened here, which lets that open return, and both are
		/// closed. A file that is not a pipe is opened without changing it and nothing is written to it.
		/// </summary>
		private async Task Answer(string reply, string answer)
		{
			var open = Task.Run(() => File.OpenHandle(reply, FileMode.Open, FileAccess.Write));
			if (await Task.WhenAny(open, Task.Delay(ReplyOpenTimeout)) != open)
			{
				try
				{
					using var readEnd = File.OpenHandle(reply, FileMode.Open, FileAccess.Read);
					(await open).Dispose();
				}
				catch { }
				warn($"named pipe {path}: nobody read the answer on {reply} within {ReplyOpenTimeout.TotalSeconds} seconds");
				return;
			}

			try
			{
				using var handle = await open;
				using var file = new FileStream(handle, FileAccess.Write, 1);
				if (file.CanSeek)
				{
					warn($"named pipe {path}: {reply} is a file, not a pipe; nothing was written to it");
					return;
				}
				var bytes = Encoding.UTF8.GetBytes(answer + "\n");
				await file.WriteAsync(bytes);
				await file.FlushAsync();
			}
			catch (Exception ex)
			{
				warn($"named pipe {path}: the answer could not be written to {reply}: {ex.Message}");
			}
		}

		public override void Close(bool removeFile)
		{
			if (closed) return;
			closed = true;
			// The reader waits for a line; one empty line wakes it, it sees it is closed and closes the stream.
			try { stream.Write("\n"u8); } catch { }
			if (removeFile)
			{
				try { File.Delete(path); } catch { }
				// Only when it is empty: a caller may still be waiting on its pipe there.
				try { Directory.Delete(replyFolder); } catch { }
			}
		}

		[DllImport("libc", SetLastError = true)]
		private static extern int mkfifo(string path, uint mode);
	}
}
