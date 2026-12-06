using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Building.Model;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.Services.SigningService;
using PLang.Utils;
using System.Collections.Concurrent;
using System.ComponentModel;

namespace PLang.Modules.PipeModule
{
	[Description("Apps on the same machine call each other's goals over a named pipe (also called a local socket): listen with `start listening on named pipe \"/ra.in\", on incoming call Allow`, call with `tell named pipe \"/ra.in\" to Add, a: 1`. Calls are signed with the caller's identity, as in iroh. Not iroh: iroh is for other machines")]
	public class Program(IPseudoRuntime pseudoRuntime, IPLangSigningService signingService) : BaseProgram
	{
		public const string KeepAliveKindPrefix = "pipe-listen-";
		public const string NotListeningKey = "PipeNotListening";
		public const string NotSignedKey = "NotSigned";
		public const string SignatureInvalidKey = "SignatureInvalid";

		/// <summary>The pipes this app listens on, by their address (the pipe file, or the pipe name on Windows).</summary>
		private static readonly ConcurrentDictionary<string, PipeListener> Listeners = new();
		private static int processExitHooked;

		[Description("Start listening on a named pipe (a local socket), so apps and programs of the same user on this machine can call goals of this app. A call must be signed with the caller's identity, as in iroh (`tell named pipe ... to X` does that); an unsigned call is declined. withoutIdentity also takes unsigned calls, e.g. from a bash script; those have no %Identity%. The goal in onIncoming is called first with %Identity% and %request% (%request.goal% and %request.parameters%) and declines by throwing an error. When it does not fail the goal runs with the parameters and %Identity%, and the answer is what it returns, as json, or {\"error\": \"...\", \"key\": \"...\", \"status\": 403}. On Linux and macOS the pipe is a file made with mode 600; a caller writes one json line to it and reads the answer from a pipe of its own in the folder `<pipe>.reply` (mode 700). A pipe left from an app that stopped is made again, and it is removed when the app stops. On Windows it is a named pipe answered on the same connection. Calls run at the same time, in this running app, so its variables stay between calls. onIncoming is required")]
		[Example("start listening on named pipe \"/ra.in\", on incoming call Allow", "name=\"/ra.in\", onIncoming=Allow")]
		[Example("start listening on local socket \"/ra.in\", on incoming call Allow", "name=\"/ra.in\", onIncoming=Allow")]
		[Example("start listening on named pipe \"/ra.in\", without identity, on incoming call Allow", "name=\"/ra.in\", withoutIdentity=true, onIncoming=Allow")]
		public async Task<(string?, IError?)> Listen(string name, GoalToCallInfo? onIncoming = null, bool withoutIdentity = false)
		{
			if (onIncoming == null || string.IsNullOrEmpty(onIncoming.Name))
			{
				return (null, new ProgramError("A goal that decides which goals may be called on the pipe is required", goalStep, function,
					FixSuggestion: "Add 'on incoming call Allow' to the step, e.g. `- start listening on named pipe \"/ra.in\", on incoming call Allow`. The goal gets %Identity% and %request% (%request.goal%, %request.parameters%) and throws an error to decline"));
			}
			var (address, addressError) = Address(name);
			if (addressError != null) return (null, addressError);

			var engineRef = IncomingCall.RootEngine(engine);
			var accessorRef = contextAccessor;
			var rootPath = fileSystem.RootDirectory;
			var callingGoal = goal;
			var callingStep = goalStep;
			Func<PipeCall, Task<string>> run = call => Run(call, address!, withoutIdentity, onIncoming, engineRef, accessorRef, rootPath, callingGoal, callingStep);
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
			Console.WriteLine($" - Listening on named pipe {address}{(withoutIdentity ? ", without identity" : "")}");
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

		[Description("Tell an app on this machine that listens on a named pipe (a local socket) to run a goal, and return what the goal returns. The call is signed with this app's identity, so the other app has %Identity%; withoutIdentity sends it unsigned, which only an app listening `without identity` takes. When nobody listens the error key is PipeNotListening; the other app's error comes back with its key and status")]
		[Example("tell named pipe \"/ra.in\" to Add, a: 1, b: 2, write to %sum%", "name=\"/ra.in\", goalName=\"Add\", parameters={\"a\":1,\"b\":2}")]
		[Example("tell local socket %pipe% to TodoAdd, text: %text%, write to %id%", "name=%pipe%, goalName=\"TodoAdd\", parameters={\"text\":\"%text%\"}")]
		[Example("tell named pipe \"/ra.in\" to Count, without identity, timeout 5 seconds, write to %count%", "name=\"/ra.in\", goalName=\"Count\", withoutIdentity=true, timeoutInSeconds=5")]
		public async Task<(object?, IError?)> Tell(string name, string goalName, Dictionary<string, object?>? parameters = null, bool withoutIdentity = false, int timeoutInSeconds = 60)
		{
			if (string.IsNullOrWhiteSpace(goalName)) return (null, new ProgramError("Say which goal the other app should run", goalStep, function));
			var (address, addressError) = Address(name);
			if (addressError != null) return (null, addressError);

			var call = new JObject
			{
				["goal"] = goalName,
				["params"] = parameters == null ? new JObject() : JObject.FromObject(parameters)
			};
			string? signature = null;
			string? payload = null;
			if (!withoutIdentity)
			{
				// Signed for this pipe, so the other app takes it only here, and once.
				call["to"] = address;
				payload = call.ToString(Formatting.None);
				signature = JsonConvert.SerializeObject(await signingService.Sign(payload, null, timeoutInSeconds));
			}

			string answer;
			try
			{
				answer = await PipeClient.Call(address!, reply =>
				{
					var line = payload == null ? (JObject)call.DeepClone() : new JObject { ["signature"] = signature, ["payload"] = payload };
					if (reply != null) line["reply"] = reply;
					return line.ToString(Formatting.None);
				}, TimeSpan.FromSeconds(timeoutInSeconds));
			}
			catch (IOException ex)
			{
				return (null, new ProgramError(ex.Message, goalStep, function, Key: NotListeningKey, StatusCode: 503,
					FixSuggestion: "Start the app that listens on the pipe, or retry: `- tell named pipe \"/ra.in\" to X, on error PipeNotListening, retry 3 times over 10 seconds`"));
			}
			catch (TimeoutException ex)
			{
				return (null, new ProgramError(ex.Message, goalStep, function, Key: "PipeTimeout", StatusCode: 504));
			}

			return PipeAnswer.Read(answer, goalStep, function);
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
		/// Runs one call on a context of its own: the signature first, then onIncoming, then the goal. %Identity% is the
		/// identity that signed the call; an unsigned call, taken only `without identity`, has none.
		/// </summary>
		private async Task<string> Run(PipeCall call, string address, bool withoutIdentity, GoalToCallInfo onIncoming, IEngine engineRef, IPLangContextAccessor accessorRef, string rootPath, Goal? callingGoal, GoalStep? callingStep)
		{
			string? identity = null;
			if (call.Signature != null)
			{
				SignedMessage? signed;
				try { signed = JsonConvert.DeserializeObject<SignedMessage>(call.Signature); }
				catch (JsonException) { signed = null; }
				if (signed == null) return PipeAnswer.Failed("Declined: the signature could not be read", SignatureInvalidKey, 401);

				var (verified, error) = await signingService.VerifySignature(signed, null, call.Payload);
				if (error != null || verified == null) return PipeAnswer.Failed("Declined: " + (error?.Message ?? "the signature is not valid"), SignatureInvalidKey, 401);
				identity = verified.Identity?.ToString();
				if (string.IsNullOrWhiteSpace(identity)) return PipeAnswer.Failed("Declined: the call has no identity", SignatureInvalidKey, 401);
				if (call.To != address) return PipeAnswer.Failed("Declined: the call was signed for another pipe", SignatureInvalidKey, 403);
			}
			else if (!withoutIdentity)
			{
				return PipeAnswer.Failed("Declined: the call is not signed. This pipe takes calls signed with an identity (`tell named pipe ... to X` signs them)", NotSignedKey, 401);
			}
			if (string.IsNullOrEmpty(call.Goal)) return PipeAnswer.Failed("No goal in the call: {\"goal\": \"...\", \"params\": {...}}", null, 400);

			IncomingCall.UseContext(engineRef, accessorRef, callingGoal, callingStep);
			using var origin = RunOrigin.External(identity);

			var gateParameters = new Dictionary<string, object?>(onIncoming.Parameters)
			{
				[ReservedKeywords.Identity] = identity,
				["request"] = new Dictionary<string, object?> { ["goal"] = call.Goal, ["parameters"] = call.Parameters }
			};
			var allowed = await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath, new GoalToCallInfo(onIncoming.Name, gateParameters));
			if (allowed.Error != null && allowed.Error is not Return)
			{
				return PipeAnswer.Failed("Declined: " + allowed.Error.Message, allowed.Error.Key, 403);
			}

			var parameters = new Dictionary<string, object?>(call.Parameters) { [ReservedKeywords.Identity] = identity };
			var ran = await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath, new GoalToCallInfo(call.Goal, parameters));
			if (ran.Error is Return ret) return PipeAnswer.Ok(IncomingCall.ReturnValue(ret));
			if (ran.Error != null) return PipeAnswer.Failed(ran.Error);
			return PipeAnswer.Ok(null);
		}
	}
}
