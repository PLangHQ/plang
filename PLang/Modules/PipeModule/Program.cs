using Microsoft.Extensions.Logging;
using PLang.Attributes;
using PLang.Building.Model;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.Utils;
using System.Collections.Concurrent;
using System.ComponentModel;

namespace PLang.Modules.PipeModule
{
	[Description("Let programs on the same machine, e.g. a bash script, call goals of this running app over a named pipe (also called a local socket): `start listening on named pipe \"/ra.in\", on incoming call Allow`. Not iroh: iroh is for other machines")]
	public class Program(IPseudoRuntime pseudoRuntime) : BaseProgram
	{
		public const string KeepAliveKindPrefix = "pipe-listen-";

		/// <summary>The pipes this app listens on, by their address (the pipe file, or the pipe name on Windows).</summary>
		private static readonly ConcurrentDictionary<string, PipeListener> Listeners = new();
		private static int processExitHooked;

		[Description("Start listening on a named pipe (a local socket), so programs of the same user on this machine can call goals of this app. On Linux and macOS the pipe is a file, made with mode 600 (only the user running the app); a pipe left from an app that stopped is made again, and it is removed when the app stops. A caller writes one line, {\"goal\": \"TodoAdd\", \"params\": {\"text\": \"x\"}, \"reply\": \"<its own pipe>\"}, and reads one line back from its own pipe, which it makes in the folder `<pipe>.reply` (made with mode 700). On Windows the caller connects to the pipe name and reads the answer on the same connection. The goal in onIncoming is called first with %goalName% and %parameters% and declines by throwing an error. When it does not fail the goal runs with the parameters, and the answer is what it returns, as json, or {\"error\": \"...\", \"key\": \"...\", \"status\": 403}. A call has no %Identity%. Calls run at the same time, in this running app, so its variables stay between calls. onIncoming is required")]
		[Example("start listening on named pipe \"/ra.in\", on incoming call Allow", "name=\"/ra.in\", onIncoming=Allow")]
		[Example("start listening on local socket \"/ra.in\", on incoming call Allow", "name=\"/ra.in\", onIncoming=Allow")]
		[Example("listen on pipe %pipePath%, on incoming call CheckCall", "name=%pipePath%, onIncoming=CheckCall")]
		public async Task<(string?, IError?)> Listen(string name, GoalToCallInfo? onIncoming = null)
		{
			if (onIncoming == null || string.IsNullOrEmpty(onIncoming.Name))
			{
				return (null, new ProgramError("A goal that decides which goals may be called on the pipe is required", goalStep, function,
					FixSuggestion: "Add 'on incoming call Allow' to the step, e.g. `- start listening on named pipe \"/ra.in\", on incoming call Allow`. The goal gets %goalName% and %parameters% and throws an error to decline"));
			}
			var (address, addressError) = Address(name);
			if (addressError != null) return (null, addressError);

			var engineRef = IncomingCall.RootEngine(engine);
			var accessorRef = contextAccessor;
			var rootPath = fileSystem.RootDirectory;
			var callingGoal = goal;
			var callingStep = goalStep;
			Func<PipeCall, Task<string>> run = call => Run(call, onIncoming, engineRef, accessorRef, rootPath, callingGoal, callingStep);
			Action<string> warn = message => logger?.LogWarning("{Message}", message);

			PipeListener listener;
			try
			{
				if (Listeners.TryRemove(address!, out var old)) Stop(old, removeFile: false);
				listener = OperatingSystem.IsWindows()
					? WindowsPipeListener.Start(address!, run, warn)
					: FifoListener.Start(address!, run, warn);
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				return (null, new ProgramError($"Could not listen on the named pipe {name}: {ex.Message}", goalStep, function, Key: "PipeNotStarted"));
			}

			Listeners[address!] = listener;
			KeepAlive(listener, KeepAliveKindPrefix + address, "named pipe " + address);
			HookProcessExit();
			Console.WriteLine($" - Listening on named pipe {address}");
			return (address, null);
		}

		[Description("Stop listening on a named pipe; on Linux and macOS its file is removed. Calls in progress still answer")]
		[Example("stop listening on named pipe \"/ra.in\"", "name=\"/ra.in\"")]
		public async Task<IError?> Close(string name)
		{
			var (address, error) = Address(name);
			if (error != null) return error;
			if (Listeners.TryRemove(address!, out var listener)) Stop(listener, removeFile: true);
			return null;
		}

		/// <summary>
		/// Stops every pipe listener. A drain leaves the pipe files, the process taking over makes its own; when the app ends
		/// they are removed.
		/// </summary>
		internal static int CloseAll(bool removeFiles)
		{
			int count = 0;
			foreach (var address in Listeners.Keys.ToList())
			{
				if (!Listeners.TryRemove(address, out var listener)) continue;
				listener.Close(removeFiles);
				count++;
			}
			return count;
		}

		private void Stop(PipeListener listener, bool removeFile)
		{
			listener.Close(removeFile);
			RemoveKeepAlive(listener, KeepAliveKindPrefix + listener.Address);
		}

		private static void HookProcessExit()
		{
			if (Interlocked.Exchange(ref processExitHooked, 1) == 1) return;
			AppDomain.CurrentDomain.ProcessExit += (_, _) => CloseAll(removeFiles: true);
		}

		/// <summary>
		/// On Linux and macOS the pipe is a file: a path of the app (`/ra.in`) or of the machine (`//run/app/ra.in`), checked
		/// like every other file path. On Windows it is the pipe name, without slashes or a \\.\pipe\ prefix.
		/// </summary>
		private (string?, IError?) Address(string name)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				return (null, new ProgramError("Say the name of the pipe, e.g. \"/ra.in\"", goalStep, function));
			}
			if (OperatingSystem.IsWindows())
			{
				const string prefix = @"\\.\pipe\";
				string pipeName = name.Trim();
				if (pipeName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) pipeName = pipeName[prefix.Length..];
				return (pipeName.Trim('/', '\\'), null);
			}
			return (fileSystem.ValidatePath(GetPath(name)), null);
		}

		/// <summary>
		/// Runs one call on a context of its own: onIncoming first, then the goal. A call comes from outside, with nobody's
		/// identity.
		/// </summary>
		private async Task<string> Run(PipeCall call, GoalToCallInfo onIncoming, IEngine engineRef, IPLangContextAccessor accessorRef, string rootPath, Goal? callingGoal, GoalStep? callingStep)
		{
			if (string.IsNullOrEmpty(call.Goal)) return PipeAnswer.Failed("No goal in the call: {\"goal\": \"...\", \"params\": {...}}", null, 400);

			IncomingCall.UseContext(engineRef, accessorRef, callingGoal, callingStep);
			using var origin = RunOrigin.External(null);

			var gateParameters = new Dictionary<string, object?>(onIncoming.Parameters)
			{
				["goalName"] = call.Goal,
				["parameters"] = call.Parameters
			};
			var allowed = await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath, new GoalToCallInfo(onIncoming.Name, gateParameters));
			if (allowed.Error != null && allowed.Error is not Return)
			{
				return PipeAnswer.Failed("Declined: " + allowed.Error.Message, allowed.Error.Key, 403);
			}

			var ran = await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath, new GoalToCallInfo(call.Goal, new Dictionary<string, object?>(call.Parameters)));
			if (ran.Error is Return ret) return PipeAnswer.Ok(IncomingCall.ReturnValue(ret));
			if (ran.Error != null) return PipeAnswer.Failed(ran.Error);
			return PipeAnswer.Ok(null);
		}
	}
}
