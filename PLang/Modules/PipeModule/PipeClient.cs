using System.IO.Pipes;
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
		/// Opening a pipe for writing waits until it has a reader. A pipe file left by an app that stopped has none, so after the
		/// timeout its read end is opened here, which lets that open return, and nobody listens.
		/// </summary>
		[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
		private static async Task Send(string path, string line, TimeSpan timeout)
		{
			var open = Task.Run(() => File.OpenHandle(path, FileMode.Open, FileAccess.Write));
			if (await Task.WhenAny(open, Task.Delay(timeout)) != open)
			{
				try
				{
					using var readEnd = File.OpenHandle(path, FileMode.Open, FileAccess.Read);
					(await open).Dispose();
				}
				catch { }
				throw new IOException($"Nobody listens on the named pipe {path}");
			}
			using var handle = await open;
			using var pipe = new FileStream(handle, FileAccess.Write, 1);
			if (pipe.CanSeek) throw new IOException($"{path} is a file, not a named pipe");
			// One write: a line under 4 KB is not mixed with lines other callers write at the same time.
			await pipe.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"));
		}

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
