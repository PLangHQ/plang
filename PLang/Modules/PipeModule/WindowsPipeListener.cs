using System.IO.Pipes;
using System.Text;

namespace PLang.Modules.PipeModule
{
	/// <summary>
	/// A named pipe on Windows. It is two-way: a caller connects, writes one request line, reads the answer line on the same
	/// connection, and the connection ends. Only the user running the app can connect.
	/// </summary>
	[System.Runtime.Versioning.SupportedOSPlatform("windows")]
	public sealed class WindowsPipeListener : PipeListener
	{
		private readonly string name;
		private readonly CancellationTokenSource stop = new();

		public override string Address => name;

		private WindowsPipeListener(string name, Func<PipeCall, Task<string>> run, Action<string> warn) : base(run, warn)
		{
			this.name = name;
		}

		public static WindowsPipeListener Start(string name, Func<PipeCall, Task<string>> run, Action<string> warn)
		{
			var listener = new WindowsPipeListener(name, run, warn);
			// The first instance is made here, so a name another app already uses is an error of the listen step.
			var first = listener.NewInstance();
			_ = Task.Run(() => listener.Accept(first));
			return listener;
		}

		private NamedPipeServerStream NewInstance() => new(name, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
			PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

		private async Task Accept(NamedPipeServerStream server)
		{
			while (!stop.IsCancellationRequested)
			{
				try
				{
					await server.WaitForConnectionAsync(stop.Token);
				}
				catch (OperationCanceledException)
				{
					server.Dispose();
					return;
				}
				catch (Exception ex)
				{
					server.Dispose();
					warn($"named pipe {name}: {ex.Message}");
					return;
				}
				var connected = server;
				_ = Task.Run(() => Serve(connected));
				server = NewInstance();
			}
			server.Dispose();
		}

		private async Task Serve(NamedPipeServerStream connection)
		{
			try
			{
				using var reader = new StreamReader(connection, new UTF8Encoding(false), false, 4096, leaveOpen: true);
				string? line = await reader.ReadLineAsync();
				if (string.IsNullOrWhiteSpace(line)) return;

				var call = PipeCall.Parse(line);
				string answer;
				if (call == null) answer = PipeAnswer.Failed("The request is not json: {\"goal\": \"...\", \"params\": {...}}", null, 400);
				else
				{
					try { answer = await run(call); }
					catch (Exception ex) { answer = PipeAnswer.Failed(ex.Message, null, 500); }
				}
				await connection.WriteAsync(Encoding.UTF8.GetBytes(answer + "\n"));
				await connection.FlushAsync();
				connection.WaitForPipeDrain();
			}
			catch (Exception ex)
			{
				warn($"named pipe {name}: {ex.Message}");
			}
			finally
			{
				connection.Dispose();
			}
		}

		public override void Close(bool removeFile)
		{
			stop.Cancel();
		}
	}
}
