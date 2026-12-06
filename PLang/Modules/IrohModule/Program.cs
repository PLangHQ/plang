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
using System.Text;

namespace PLang.Modules.IrohModule
{
	[Description("Talk to other plang apps over iroh, peer to peer by key and not by ip. Get, or create when missing, the endpoint key to print or share (`get iroh key`), listen for signed commands (`start listening`), connect to a peer by its key (`connect to`) and tell it to run a goal (`tell %peer% to Update`). Listen and connect can bind a fixed UDP port (`on udp port 7000`)")]
	public class Program(IPseudoRuntime pseudoRuntime, IPLangSigningService signingService) : BaseProgram
	{
		public const string Alpn = "plang/tell/1";
		private const string SignatureFileExtension = ".signature";
		private const int MaxSignatureFileBytes = 16 * 1024;
		private const string SecretKeyPrefix = "IrohSecretKey_";
		private const int MaxHeaderBytes = 1024 * 1024;
		private const int MaxAnswerBytes = 16 * 1024 * 1024;
		private const int ChunkTimeoutMilliseconds = 30000;
		private const long DefaultMaxFileBytes = 512L * 1024 * 1024;
		private const string MaxFileBytesSetting = "IrohMaxFileBytes";
		private const string IncomingFolder = "/.tmp/iroh";
		private const int MaxFilesInCommand = 10000;
		private const string RequestParameter = "request";

		private static readonly ConcurrentDictionary<string, IrohEndpoint> Endpoints = new();
		internal static int EndpointCount => Endpoints.Count;

		public record IrohKey(string Name, string EndpointId);
		public record IrohListener(string Name, string EndpointId, string Ticket);
		/// <summary>
		/// One open connection to a peer. Target is the key it is known by in this app: the endpoint id (or ticket) it was
		/// connected to, or the %Identity% that signed the commands of a peer that connected to this app.
		/// </summary>
		[JsonConverter(typeof(IrohPeerReader))]
		public record IrohPeer(string Target, string? EndpointId, [property: JsonIgnore] IrohConnection Connection) : PLang.Models.ILiveValue;

		/// <summary>
		/// What this app does with what a peer writes out or asks (`write out %x% to %peer%`, `ask user "..." to %peer%`).
		/// Given on `start listening` / `connect` as `on output call X, on ask call Y`.
		/// </summary>
		public record PeerHandlers(GoalToCallInfo? OnOutput, GoalToCallInfo? OnAsk);

		/// <summary>
		/// A question a peer asked, as %callback% in the on ask goal: `answer %callback% with %answer%` sends the answer back
		/// to the peer, which goes on with its goal from the ask step.
		/// </summary>
		public record IrohAskCallback(string Callback, [property: JsonIgnore] IrohPeer Peer) : PLang.Models.ILiveValue;

		/// <summary>Command names the runtime itself answers, never goals of the app.</summary>
		public const string OutputCommand = "!output";
		public const string AskCommand = "!ask";
		public const string AnswerCommand = "!answer";

		/// <summary>
		/// A peer given as its key (text) or as a peer that was serialized is the connection kept under that key, so
		/// `tell %key%` works whether the step was built for a peer or for a key. Not connected: a peer without a
		/// connection, which tell answers with NotConnected.
		/// </summary>
		internal sealed class IrohPeerReader : JsonConverter
		{
			public override bool CanConvert(Type objectType) => objectType == typeof(IrohPeer);
			public override bool CanWrite => false;
			public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer) => throw new NotSupportedException();

			public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
			{
				var token = JToken.Load(reader);
				string? key = token.Type switch
				{
					JTokenType.String => token.ToString(),
					JTokenType.Object => token["Target"]?.ToString() ?? token["target"]?.ToString(),
					_ => null
				};
				if (string.IsNullOrWhiteSpace(key)) return null;
				return FindPeer(key) ?? new IrohPeer(PeerKey(key), null, null!);
			}
		}

		public const string NotConnectedKey = "NotConnected";
		private const string PeerKeepAliveKind = "iroh-listen-peer-";

		/// <summary>
		/// The open connections, one for each key: the endpoint id a connect went to, or the %Identity% of a peer that
		/// connected to this app. A connection stays here, and keeps the app alive when this app made it, until the peer,
		/// the network or disconnect closes it.
		/// </summary>
		private static readonly ConcurrentDictionary<string, IrohPeer> Peers = new();
		private static readonly ConcurrentDictionary<string, SemaphoreSlim> ConnectLocks = new();

		private static string PeerKey(string key) => key.Trim().Trim('﻿').Trim();

		/// <summary>The open connection kept under this key; null when there is none.</summary>
		private static IrohPeer? FindPeer(string? key)
		{
			if (string.IsNullOrWhiteSpace(key)) return null;
			key = PeerKey(key);
			if (!Peers.TryGetValue(key, out var peer)) return null;
			if (!peer.Connection.IsDisposed) return peer;
			Peers.TryRemove(new KeyValuePair<string, IrohPeer>(key, peer));
			return null;
		}

		/// <summary>Keeps the peer under its key; another connection kept under that key is closed, one connection per key.</summary>
		private static void AddPeer(IrohPeer peer)
		{
			Peers.AddOrUpdate(peer.Target, peer, (_, old) =>
			{
				if (!ReferenceEquals(old.Connection, peer.Connection)) old.Connection.Dispose();
				return peer;
			});
		}

		/// <summary>Takes the connection out of the open connections and out of what keeps the app alive; disposes it when asked.</summary>
		private void RemovePeer(IrohConnection connection, bool dispose)
		{
			foreach (var entry in Peers.Where(p => ReferenceEquals(p.Value.Connection, connection)).ToList())
			{
				Peers.TryRemove(entry);
			}
			if (dispose) connection.Dispose();
			RemoveKeepAlive(connection, PeerKeepAliveKind + connection.Id);
		}

		[Description("Create a new iroh endpoint key with a name, saved in settings, and return its endpoint id to print or share. When the key exists it is an error (key IrohKeyExists, 409), unless replace is true; a new key changes the endpoint id peers dial. To read the key, or create it only when it is missing, use `get iroh key`. The secret is never returned")]
		[Example("create iroh key 'kiosk', write to %key%", "name=\"kiosk\"")]
		[Example("create iroh key 'kiosk', replace, write to %key%", "name=\"kiosk\", replace=true")]
		public async Task<(IrohKey?, IError?)> CreateKey(string name = "default", bool replace = false)
		{
			string settingKey = SecretKeyPrefix + name;
			string? secret = settings.GetOrDefault<string?>(typeof(Program), settingKey, null);
			if (!string.IsNullOrEmpty(secret) && !replace)
			{
				return (null, new ProgramError($"Iroh key '{name}' exists. Add `replace` to make a new one; it changes the endpoint id peers dial.",
					goalStep, function, Key: "IrohKeyExists", StatusCode: 409,
					FixSuggestion: $"Use `get iroh key '{name}'` to read the key, or `create iroh key '{name}', replace` to make a new one"));
			}
			if (Endpoints.ContainsKey(name))
			{
				return (null, new ProgramError($"Iroh key '{name}' is in use by an endpoint in this app, so it cannot be replaced while it runs",
					goalStep, function, Key: "IrohKeyInUse", StatusCode: 409,
					FixSuggestion: $"stop iroh, key '{name}' first"));
			}

			secret = IrohKeys.Generate().Secret;
			settings.Set(typeof(Program), settingKey, secret);
			return (new IrohKey(name, IrohKeys.IdFromSecret(secret)), null);
		}

		[Description("Get the endpoint id of a named iroh key. The key is created when it does not exist")]
		[Example("get iroh key, write to %key%", "name=\"default\"")]
		[Example("get iroh key 'kiosk', write to %key%", "name=\"kiosk\"")]
		public async Task<IrohKey> GetKey(string name = "default")
		{
			return new IrohKey(name, IrohKeys.IdFromSecret(GetOrCreateSecret(name)));
		}

		private string GetOrCreateSecret(string keyName)
		{
			string settingKey = SecretKeyPrefix + keyName;
			string? secret = settings.GetOrDefault<string?>(typeof(Program), settingKey, null);
			if (string.IsNullOrEmpty(secret))
			{
				secret = IrohKeys.Generate().Secret;
				settings.Set(typeof(Program), settingKey, secret);
			}
			return secret;
		}

		[Description("Start listening for iroh peers. Every incoming command must be signed, an unsigned or badly signed one is declined and its connection closed. The goal in onIncoming is called first with %Identity% (the signer), %goalName%, %parameters%, %EndpointId% and %peer% (the connection the command came on) (and %fileName% and %fileSize% when a file comes with the command, the file is not received until this goal has not failed), and it decides if the identity is allowed by throwing an error to decline. When it does not fail the requested goal runs, also with %peer% and %Identity%, and what it returns goes back to the caller. An allowed peer's connection is kept under its %Identity% (one connection per identity), so any run can tell it on that connection while it is open: `tell %watcherIdentity% to Ingest`. onClosed is called with %peer% when the peer or the network closes a connection. onIncoming is required")]
		[Example("start listening, on incoming call Allow, write to %listener%", "onIncoming=Allow")]
		[Example("listen on iroh 'kiosk', on incoming call Allow", "keyName=\"kiosk\", onIncoming=Allow")]
		[Example("start listening on udp port 7000, on incoming call Allow", "onIncoming=Allow, port=7000")]
		[Example("start listening on udp port 47000, on incoming call Allow, on closed call PeerGone, write to %listener%", "onIncoming=Allow, onClosed=PeerGone, port=47000")]
		public async Task<(IrohListener?, IError?)> Listen(GoalToCallInfo? onIncoming = null, string keyName = "default", bool useRelay = true,
			[Description(PortDescription)] int port = 0, GoalToCallInfo? onClosed = null,
			[Description("The goal called with %message% and %peer% when a peer writes out to this app (`write out %x% to %peer%` in the peer), `on output call X`")] GoalToCallInfo? onOutput = null,
			[Description("The goal called with %question%, %callback% and %peer% when a peer asks this app (`ask user \"...\" to %peer%` in the peer), `on ask call X`. It answers with `answer %callback% with %answer%`")] GoalToCallInfo? onAsk = null)
		{
			var peerHandlers = new PeerHandlers(onOutput, onAsk);
			if (onIncoming == null || string.IsNullOrEmpty(onIncoming.Name))
			{
				return (null, new ProgramError("A goal that validates who may tell this app what to do is required", goalStep, function,
					FixSuggestion: "Add 'on incoming call Allow' to the step, e.g. `- start listening, on incoming call Allow`. The goal gets %Identity% and throws an error to decline"));
			}

			var (endpoint, error) = GetEndpoint(keyName, useRelay, port);
			if (error != null) return (null, error);

			var listener = new IrohListener(keyName, endpoint!.Id, endpoint.Ticket());
			RemoveOldReceivedFiles(fileSystem.RootDirectory);

			var engineRef = IncomingCall.RootEngine(engine);
			var accessorRef = contextAccessor;
			var rootPath = fileSystem.RootDirectory;
			var callingGoal = goal;
			var callingStep = goalStep;
			Action<IrohConnection> connectionClosed = connection =>
			{
				var key = Peers.FirstOrDefault(p => ReferenceEquals(p.Value.Connection, connection)).Key;
				RemovePeer(connection, dispose: false);
				if (onClosed != null && connection.ClosedByPeer)
				{
					RunClosed(onClosed, new IrohPeer(key ?? "", null, connection), engineRef, accessorRef, rootPath, callingGoal, callingStep).GetAwaiter().GetResult();
				}
			};
			_ = Task.Factory.StartNew(() => endpoint.Serve(
				(stream, connection) => HandleStream(stream, connection, null, endpoint, onIncoming, engineRef, accessorRef, rootPath, callingGoal, callingStep, peerHandlers),
				ex => logger?.LogWarning("iroh: {Message}", ex.Message), connectionClosed), TaskCreationOptions.LongRunning);

			KeepAlive(endpoint, "iroh-listen-" + keyName);
			Console.WriteLine($" - Listening on iroh '{keyName}' {endpoint.Id}");
			return (listener, null);
		}

		[Description("Connect to a peer by its endpoint id (or a full ticket). The connection is kept under that key and stays open, keeping the app alive, until the peer, the network or `disconnect from <key>` closes it; one connection per key, a connect to a key that is connected returns the open connection. Any run tells the peer by its key: `tell %agentEndpoint% to Snapshot`. onClosed is called when the peer or the network closes it (not when this app disconnects), use it to connect again. With onIncoming the peer can also tell this app on the same connection: every command must be signed, onIncoming is called first and declines by throwing an error, exactly as in `start listening`, then the requested goal runs")]
		[Example("connect to %kioskKey%, on closed call Redial, write to %agent%", "target=%kioskKey%, onClosed=Redial")]
		[Example("connect to iroh peer %id%, key 'admin', write to %agent%", "target=%id%, keyName=\"admin\"")]
		[Example("connect to %agentEndpoint%, on udp port 47001, write to %agent%", "target=%agentEndpoint%, port=47001")]
		[Example("connect to %agentEndpoint%, on incoming call Allow, on closed call Reconnect, write to %agent%", "target=%agentEndpoint%, onIncoming=Allow, onClosed=Reconnect")]
		public async Task<(IrohPeer?, IError?)> Connect(string target, GoalToCallInfo? onClosed = null, string keyName = "default", bool useRelay = true,
			[Description(PortDescription)] int port = 0, GoalToCallInfo? onIncoming = null,
			[Description("The goal called with %message% and %peer% when the peer writes out to this app, `on output call X`. Needs onIncoming")] GoalToCallInfo? onOutput = null,
			[Description("The goal called with %question%, %callback% and %peer% when the peer asks this app, `on ask call X`; it answers with `answer %callback% with %answer%`. Needs onIncoming")] GoalToCallInfo? onAsk = null)
		{
			var peerHandlers = new PeerHandlers(onOutput, onAsk);
			if (string.IsNullOrWhiteSpace(target))
			{
				return (null, new ProgramError("Say which peer to connect to, its endpoint id or ticket", goalStep, function));
			}
			target = PeerKey(target);

			// One connection per key: two runs connecting to the same peer at once share the connection
			var connectLock = ConnectLocks.GetOrAdd(target, _ => new SemaphoreSlim(1, 1));
			await connectLock.WaitAsync();
			try
			{
				var open = FindPeer(target);
				if (open != null) return (open, null);

				var (endpoint, error) = GetEndpoint(keyName, useRelay, port);
				if (error != null) return (null, error);

				IrohConnection connection;
				try
				{
					connection = await Task.Run(() => endpoint!.Connect(target));
				}
				catch (Exception ex)
				{
					return (null, new ProgramError(ex.Message, goalStep, function, Key: NotConnectedKey));
				}

				string? endpointId = IrohEndpoint.IsTicket(target) ? null : target;
				var peer = new IrohPeer(target, endpointId, connection);
				AddPeer(peer);
				KeepAlive(connection, PeerKeepAliveKind + connection.Id, "iroh connection to " + target);

				var engineRef = IncomingCall.RootEngine(engine);
				var accessorRef = contextAccessor;
				var rootPath = fileSystem.RootDirectory;
				var callingGoal = goal;
				var callingStep = goalStep;
				// A thread waits until the connection ends: for the streams the peer opens when it may tell this app
				// (a disconnect then takes effect when the peer next sends or closes), otherwise in short polls.
				_ = Task.Factory.StartNew(async () =>
				{
					if (onIncoming != null)
					{
						connection.ServeStreams(
							stream => HandleStream(stream, connection, peer, endpoint!, onIncoming, engineRef, accessorRef, rootPath, callingGoal, callingStep, peerHandlers),
							ex => logger?.LogWarning("iroh: {Message}", ex.Message));
					}
					else
					{
						connection.WaitUntilClosed();
						connection.Dispose();
					}
					await ConnectionEnded(peer, onClosed, engineRef, accessorRef, rootPath, callingGoal, callingStep);
				}, TaskCreationOptions.LongRunning);

				return (peer, null);
			}
			finally
			{
				connectLock.Release();
			}
		}

		/// <summary>
		/// A connection this app made has ended. onClosed runs only when the peer or the network ended it, not when this app
		/// disconnected, so a goal that connects again does not loop. The connection leaves the open connections first, so
		/// that goal's connect makes a new one, and it stops keeping the app alive only after onClosed, so the app does not
		/// end while that goal connects again.
		/// </summary>
		private async Task ConnectionEnded(IrohPeer peer, GoalToCallInfo? onClosed, IEngine engineRef, IPLangContextAccessor accessorRef, string rootPath, Goal? callingGoal, GoalStep? callingStep)
		{
			foreach (var entry in Peers.Where(p => ReferenceEquals(p.Value.Connection, peer.Connection)).ToList())
			{
				Peers.TryRemove(entry);
			}
			try
			{
				if (onClosed != null && peer.Connection.ClosedByPeer) await RunClosed(onClosed, peer, engineRef, accessorRef, rootPath, callingGoal, callingStep);
			}
			finally
			{
				RemovePeer(peer.Connection, dispose: false);
			}
		}

		private async Task RunClosed(GoalToCallInfo onClosed, IrohPeer peer, IEngine engineRef, IPLangContextAccessor accessorRef, string rootPath, Goal? callingGoal, GoalStep? callingStep)
		{
			IncomingCall.UseContext(engineRef, accessorRef, callingGoal, callingStep);
			var parameters = new Dictionary<string, object?>(onClosed.Parameters) { ["peer"] = peer };
			// The peer or the network closed it: a run from outside, with nobody's identity.
			using var origin = RunOrigin.External(null);
			await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath, new GoalToCallInfo(onClosed.Name, parameters));
		}

		[Description("Close the connection to a peer (%peer% from connect or of an incoming command)")]
		[Example("disconnect from %agent%", "peer=%agent%")]
		public async Task Disconnect(IrohPeer peer)
		{
			if (peer?.Connection != null) RemovePeer(peer.Connection, dispose: true);
		}

		[Description("Close the connection to a peer by its key: the endpoint id it was connected to, or the %Identity% of a peer that connected to this app. Nothing happens when it is not connected")]
		[Example("disconnect from %agentEndpoint%", "peerId=%agentEndpoint%")]
		[Example("close connection %server.endpoint%", "peerId=%server.endpoint%")]
		public async Task DisconnectById(string peerId)
		{
			var peer = FindPeer(peerId);
			if (peer != null) RemovePeer(peer.Connection, dispose: true);
		}

		[Description("Tell a connected peer to run a goal in its app. The peer is one from connect, or %peer% of an incoming command (tells it back on the same connection). The command is signed with your identity, the peer decides if it will run it. Returns what the remote goal returns")]
		[Example("tell %agent% to Update, version: \"1\", write to %result%", "goalName=\"Update\", parameters={\"version\":\"1\"}")]
		[Example("tell %agent% to RestartKiosk, timeout 30 seconds, write to %result%", "goalName=\"RestartKiosk\", timeoutInSeconds=30")]
		[Example("tell %agent% to Update, file: %package%, write to %result%", "goalName=\"Update\", files=%package%")]
		[Example("tell %agent% to Install, files: %release%, timeout 600 seconds, write to %result%", "goalName=\"Install\", files=%release%, timeoutInSeconds=600")]
		[Example("tell %agent% to Update, files: \"/dist\", on progress call ShowProgress, timeout 600 seconds", "goalName=\"Update\", files=\"/dist\", onProgress={\"Name\":\"ShowProgress\"}, timeoutInSeconds=600")]
		[Example("tell %peer% to Ingest, seq: %seq%, write to %result%", "goalName=\"Ingest\", parameters={\"seq\":\"%seq%\"}")]
		public async Task<(object?, IError?)> Tell(IrohPeer peer, string goalName, Dictionary<string, object?>? parameters = null,
			[Description(FilesDescription)] object? files = null,
			[Description("Same as files, one path. Kept for steps that say file")] string? file = null,
			[Description(OnProgressDescription)] GoalToCallInfo? onProgress = null,
			int progressEveryInSeconds = 1,
			int timeoutInSeconds = 60, int expiresInSeconds = 120)
		{
			// A peer whose connection has closed is told on the connection now kept under its key, e.g. after a reconnect.
			if (peer != null && (peer.Connection == null || peer.Connection.IsDisposed)) peer = FindPeer(peer.Target) ?? peer;
			return await TellConnected(peer, goalName, parameters, files ?? file, onProgress, progressEveryInSeconds, timeoutInSeconds, expiresInSeconds);
		}

		[Description("Tell a peer by its key to run a goal in its app, on its open connection: the endpoint id it was connected to (`connect to <key>`), or the %Identity% of a peer that connected to this app. When it is not connected the error key is NotConnected, so connect with on error and retry. Same as tell otherwise")]
		[Example("tell %agentEndpoint% to Snapshot, write to %snapshot%, on error NotConnected call Connect, retry 3 times over 1 minute", "peerId=%agentEndpoint%, goalName=\"Snapshot\"")]
		[Example("tell %watcherIdentity% to Ingest, seq: %seq%, write to %result%", "peerId=%watcherIdentity%, goalName=\"Ingest\", parameters={\"seq\":\"%seq%\"}")]
		[Example("tell peer %Identity% to Ingest, write to %result%", "peerId=%Identity%, goalName=\"Ingest\"")]
		public async Task<(object?, IError?)> TellById(string peerId, string goalName, Dictionary<string, object?>? parameters = null,
			[Description(FilesDescription)] object? files = null,
			[Description("Same as files, one path. Kept for steps that say file")] string? file = null,
			[Description(OnProgressDescription)] GoalToCallInfo? onProgress = null,
			int progressEveryInSeconds = 1,
			int timeoutInSeconds = 60, int expiresInSeconds = 120)
		{
			return await TellConnected(FindPeer(peerId), goalName, parameters, files ?? file, onProgress, progressEveryInSeconds, timeoutInSeconds, expiresInSeconds);
		}

		private const string FilesDescription = "What to send with the command: a path of a file or of a folder (all files in it, with the folders under it), or a list of paths. They go over the connection as a stream, nothing is cut up by the app. Sizes and sha256 are in the signed command; the peer checks them, saves the files and gives the goal `%request.files%`, the saved paths, one for each file";
		private const string OnProgressDescription = "Goal that runs about every progressEveryInSeconds (default 1) while the files are sent, and once more when they are sent. It gets %sent% and %total% (bytes), %percent%, %fileName% (the file being sent), %fileNumber% and %fileCount%";

		private async Task<(object?, IError?)> TellConnected(IrohPeer? connected, string goalName, Dictionary<string, object?>? parameters, object? files,
			GoalToCallInfo? onProgress, int progressEveryInSeconds, int timeoutInSeconds, int expiresInSeconds)
		{
			if (connected?.Connection == null || connected.Connection.IsDisposed)
			{
				return (null, new ProgramError("The peer is not connected", goalStep, function, Key: NotConnectedKey,
					FixSuggestion: "Connect when the tell fails, e.g. `- tell %agentEndpoint% to X, on error NotConnected call Connect, retry 3 times over 1 minute` with `- connect to %agentEndpoint%` in Connect. A peer that connected to this app is told while its connection is open; when it has closed, the peer must connect again"));
			}
			if (string.IsNullOrWhiteSpace(goalName))
			{
				return (null, new ProgramError("goalName is empty, say which goal the peer should run", goalStep, function));
			}

			var payload = new JObject
			{
				["goal"] = goalName,
				["parameters"] = parameters == null ? new JObject() : JObject.FromObject(parameters),
				["created"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
			};
			if (connected.EndpointId != null) payload["to"] = connected.EndpointId;

			SendFilesStream? fileStream = null;
			if (files != null)
			{
				var (toSend, filesError) = FindFilesToSend(files);
				if (filesError != null) return (null, filesError);

				var described = new JArray();
				foreach (var send in toSend)
				{
					described.Add(new JObject
					{
						["name"] = send.Name,
						["size"] = send.Size,
						["sha256"] = await Task.Run(() => HashFile(send.Path))
					});
				}

				// One file with no folder in its name is described the way older runtimes read it.
				if (toSend.Count == 1 && !toSend[0].Name.Contains('/'))
				{
					payload["file"] = described[0];

					// A file that has a signature file (<file>.signature, see `write to file ..., identity: default`) sends it along inside
					// the signed command; the receiver saves it next to the file so `validate file signature` works there.
					string sidecar = toSend[0].Path + SignatureFileExtension;
					if (File.Exists(sidecar) && new FileInfo(sidecar).Length <= MaxSignatureFileBytes)
					{
						payload["fileSignature"] = await File.ReadAllTextAsync(sidecar);
					}
				}
				else
				{
					payload["files"] = described;
				}
				fileStream = new SendFilesStream(toSend);
			}

			string payloadJson = payload.ToString(Formatting.None);
			var signature = await signingService.Sign(payloadJson, null, expiresInSeconds);
			string request = JsonConvert.SerializeObject(new TellRequest(JsonConvert.SerializeObject(signature), payloadJson));

			byte[] answerBytes;
			IError? progressError = null;
			try
			{
				using (fileStream)
				{
					var sending = Task.Run(() => connected.Connection.Request(Encoding.UTF8.GetBytes(request), fileStream, ChunkTimeoutMilliseconds, timeoutInSeconds * 1000, MaxAnswerBytes));

					if (fileStream != null && onProgress != null)
					{
						var every = TimeSpan.FromSeconds(Math.Max(1, progressEveryInSeconds));
						while (await Task.WhenAny(sending, Task.Delay(every)) != sending && progressError == null)
						{
							progressError = await RunProgress(onProgress, fileStream);
						}
					}
					answerBytes = await sending;
					if (fileStream != null && onProgress != null && progressError == null)
					{
						progressError = await RunProgress(onProgress, fileStream);
					}
				}
			}
			catch (IrohConnectionEndedException ex)
			{
				RemovePeer(connected.Connection, dispose: true);
				return (null, new ProgramError("The peer is not connected: " + ex.Message, goalStep, function, Key: NotConnectedKey,
					FixSuggestion: "Connect again when the tell fails, e.g. `- tell %agentEndpoint% to X, on error NotConnected call Connect, retry 3 times over 1 minute`"));
			}
			catch (Exception ex)
			{
				return (null, new ProgramError(ex.Message, goalStep, function,
					FixSuggestion: "The connection may be closed. Connect again and retry the tell"));
			}

			var answer = JsonConvert.DeserializeObject<TellAnswer>(Encoding.UTF8.GetString(answerBytes));
			if (answer == null) return (null, new ProgramError("The peer sent an answer that could not be read", goalStep, function));
			if (!answer.Ok) return (null, new ProgramError(answer.Error ?? "The peer declined", goalStep, function,
				Key: string.IsNullOrEmpty(answer.ErrorKey) ? "ProgramError" : answer.ErrorKey, StatusCode: answer.StatusCode));

			// The files were sent and the peer answered; a progress goal that failed is reported now, not in the middle of the upload.
			if (progressError != null) return (null, progressError);

			return (answer.Result, null);
		}

		private async Task<IError?> RunProgress(GoalToCallInfo onProgress, SendFilesStream sending)
		{
			long sent = sending.Sent;
			var info = new GoalToCallInfo(onProgress.Name, new Dictionary<string, object?>(onProgress.Parameters)
			{
				["sent"] = sent,
				["total"] = sending.Total,
				["percent"] = sending.Total == 0 ? 100 : (int)(sent * 100 / sending.Total),
				["fileName"] = sending.FileName,
				["fileNumber"] = sending.FileNumber,
				["fileCount"] = sending.FileCount
			}) { Path = onProgress.Path };
			var (_, error) = await GetProgramModule<CallGoalModule.Program>().RunGoal(info);
			return error;
		}

		/// <summary>The files a path, a folder or a list of them stand for. A folder gives its files and the folders under it, named relative to it.</summary>
		private (List<SendFile> Files, IError? Error) FindFilesToSend(object files)
		{
			var paths = files is string text ? [text] : (files as System.Collections.IEnumerable)?.Cast<object?>().Select(p => p?.ToString()).ToList() ?? [files.ToString()];

			var found = new List<SendFile>();
			foreach (var item in paths)
			{
				if (string.IsNullOrWhiteSpace(item)) continue;

				string path = GetPath(item);
				if (Directory.Exists(path))
				{
					foreach (var inFolder in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
					{
						found.Add(new SendFile(inFolder, Path.GetRelativePath(path, inFolder).Replace('\\', '/'), new FileInfo(inFolder).Length));
					}
				}
				else if (File.Exists(path))
				{
					found.Add(new SendFile(path, Path.GetFileName(path), new FileInfo(path).Length));
				}
				else
				{
					return ([], new ProgramError($"The file to send does not exist: {item}", goalStep, function));
				}
			}

			if (found.Count == 0) return ([], new ProgramError("There are no files to send", goalStep, function));

			var duplicate = found.GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(p => p.Count() > 1);
			if (duplicate != null)
			{
				return ([], new ProgramError($"Two of the files are saved under the name {duplicate.Key}", goalStep, function,
					FixSuggestion: "Send a folder, where the files keep their folders, or files with different names"));
			}
			return (found, null);
		}

		[Description("Stop listening and close the endpoint of a named key")]
		[Example("stop iroh, key 'kiosk'", "keyName=\"kiosk\"")]
		public async Task Close(string keyName = "default")
		{
			if (Endpoints.TryRemove(keyName, out var endpoint))
			{
				RemoveKeepAlive(endpoint, "iroh-listen-" + keyName);
				endpoint.Dispose();
			}
		}

		/// <summary>
		/// Used by `drain app`: closes every connection of every endpoint, then the endpoints, so the peers see the
		/// connection drop and dial again (the next process listens on the same key). Returns how many of each were closed.
		/// </summary>
		internal static (int Endpoints, int Connections) CloseAll()
		{
			int endpoints = 0, connections = 0;
			foreach (var keyName in Endpoints.Keys.ToList())
			{
				if (!Endpoints.TryRemove(keyName, out var endpoint)) continue;
				connections += endpoint.CloseConnections();
				endpoint.Dispose();
				endpoints++;
			}
			return (endpoints, connections);
		}

		private const string PortDescription = "UDP port the endpoint binds, on IPv4 and IPv6, for a firewall rule or a NAT port forward. 0 (the default) takes a free port. The first listen or connect of a key binds it; a later one uses that endpoint as it is";

		private (IrohEndpoint?, IError?) GetEndpoint(string keyName, bool useRelay, int port)
		{
			if (port < 0 || port > 65535)
			{
				return (null, new ProgramError($"The port must be from 0 to 65535, got {port}", goalStep, function));
			}
			try
			{
				var endpoint = Endpoints.GetOrAdd(keyName, _ => IrohEndpoint.Bind(GetOrCreateSecret(keyName), Alpn, useRelay, port));
				return (endpoint, null);
			}
			catch (Exception ex)
			{
				return (null, new ProgramError("Could not start iroh: " + ex.Message, goalStep, function));
			}
		}

		/// <summary>
		/// Serves one command a peer sent on the connection. connectedPeer is the peer this app connected to (connect with
		/// onIncoming); null for a connection accepted by listen, which is kept under the %Identity% that signed the command
		/// once onIncoming allows it, and closed when the command is not signed.
		/// </summary>
		private async Task HandleStream(IrohStream stream, IrohConnection connection, IrohPeer? connectedPeer, IrohEndpoint endpoint, GoalToCallInfo onIncoming, IEngine engineRef, IPLangContextAccessor accessorRef, string rootPath, Goal? callingGoal, GoalStep? callingStep, PeerHandlers peerHandlers)
		{
			IncomingCall.UseContext(engineRef, accessorRef, callingGoal, callingStep);
			TellAnswer answer;
			string? receivedFolder = null;
			try
			{
				(answer, receivedFolder) = await Process(stream, connection, connectedPeer, endpoint, onIncoming, engineRef, accessorRef, rootPath, peerHandlers);
			}
			catch (Exception ex)
			{
				logger?.LogWarning(ex, "iroh: a command could not be processed");
				answer = new TellAnswer(false, null, "Declined: the command could not be read", 400);
			}

			if (!answer.Ok && receivedFolder != null)
			{
				try { Directory.Delete(receivedFolder, true); } catch { }
			}

			try { stream.WriteAndFinish(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(answer))); } catch { }

			// Without an identity the connection has no key and nothing may come over it
			if (connectedPeer == null && answer.StatusCode == 401) RemovePeer(connection, dispose: true);
		}

		private async Task<(TellAnswer Answer, string? ReceivedFolder)> Process(IrohStream stream, IrohConnection connection, IrohPeer? connectedPeer, IrohEndpoint endpoint, GoalToCallInfo onIncoming, IEngine engineRef, IPLangContextAccessor accessorRef, string rootPath, PeerHandlers peerHandlers)
		{
			byte[] lengthBytes = new byte[4];
			if (!stream.ReadExactly(lengthBytes, 4, ChunkTimeoutMilliseconds))
			{
				return (new TellAnswer(false, null, "Declined: the command is not signed", 401), null);
			}
			int headerLength = (lengthBytes[0] << 24) | (lengthBytes[1] << 16) | (lengthBytes[2] << 8) | lengthBytes[3];
			if (headerLength <= 0 || headerLength > MaxHeaderBytes)
			{
				return (new TellAnswer(false, null, "Declined: the command header is not valid", 400), null);
			}
			byte[] headerBytes = new byte[headerLength];
			if (!stream.ReadExactly(headerBytes, headerLength, ChunkTimeoutMilliseconds))
			{
				return (new TellAnswer(false, null, "Declined: the command header is not valid", 400), null);
			}

			return await Process(stream, headerBytes, connection, connectedPeer, endpoint, onIncoming, engineRef, accessorRef, rootPath, peerHandlers);
		}

		private async Task<(TellAnswer Answer, string? ReceivedFolder)> Process(IrohStream stream, byte[] bytes, IrohConnection connection, IrohPeer? connectedPeer, IrohEndpoint endpoint, GoalToCallInfo onIncoming, IEngine engineRef, IPLangContextAccessor accessorRef, string rootPath, PeerHandlers peerHandlers)
		{
			var request = JsonConvert.DeserializeObject<TellRequest>(Encoding.UTF8.GetString(bytes));
			if (request == null || string.IsNullOrEmpty(request.Signature) || string.IsNullOrEmpty(request.Payload))
			{
				return (new TellAnswer(false, null, "Declined: the command is not signed", 401), null);
			}

			SignedMessage? signed;
			try { signed = JsonConvert.DeserializeObject<SignedMessage>(request.Signature); }
			catch { signed = null; }
			if (signed == null) return (new TellAnswer(false, null, "Declined: the signature could not be read", 401), null);

			var (verified, error) = await signingService.VerifySignature(signed, null, request.Payload);
			if (error != null || verified == null)
			{
				return (new TellAnswer(false, null, "Declined: " + (error?.Message ?? "the signature is not valid"), 401), null);
			}

			string? identity = verified.Identity?.ToString();
			if (string.IsNullOrWhiteSpace(identity))
			{
				return (new TellAnswer(false, null, "Declined: the command has no identity", 401), null);
			}
			var peer = connectedPeer ?? new IrohPeer(PeerKey(identity), null, connection);

			var payload = JObject.Parse(request.Payload);
			string? to = payload["to"]?.ToString();
			if (!string.IsNullOrEmpty(to) && to != endpoint.Id)
			{
				return (new TellAnswer(false, null, "Declined: the command was signed for another endpoint", 403), null);
			}

			string goalName = payload["goal"]?.ToString() ?? "";
			if (string.IsNullOrWhiteSpace(goalName)) return (new TellAnswer(false, null, "Declined: no goal in the command", 400), null);

			var parameters = (payload["parameters"] as JObject)?.ToObject<Dictionary<string, object?>>() ?? new Dictionary<string, object?>();

			var incoming = DescribedFiles(payload);
			if (incoming == null)
			{
				return (new TellAnswer(false, null, "Declined: the files in the command are not described correctly", 400), null);
			}
			long totalSize = incoming.Sum(p => p.Size);
			long maxFileBytes = settings.GetOrDefault(typeof(Program), MaxFileBytesSetting, DefaultMaxFileBytes);
			if (totalSize > maxFileBytes)
			{
				return (new TellAnswer(false, null, $"Declined: the files are {totalSize} bytes, this app takes at most {maxFileBytes}", 413), null);
			}

			var gateParameters = new Dictionary<string, object?>(onIncoming.Parameters)
			{
				[ReservedKeywords.Identity] = verified.Identity,
				["goalName"] = goalName,
				["parameters"] = parameters,
				["EndpointId"] = endpoint.Id,
				["peer"] = peer
			};
			if (incoming.Count > 0)
			{
				if (incoming.Count == 1) gateParameters["fileName"] = incoming[0].Name;
				gateParameters["fileNames"] = incoming.Select(p => p.Name).ToList();
				gateParameters["fileCount"] = incoming.Count;
				gateParameters["fileSize"] = totalSize;
			}
			// A command comes from outside: %Identity% is the identity that signed it, in the gate and in the goal it runs.
			using var origin = RunOrigin.External(verified.Identity?.ToString());
			var allowed = await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath, new GoalToCallInfo(onIncoming.Name, gateParameters));
			if (allowed.Error != null && allowed.Error is not Return)
			{
				return (new TellAnswer(false, null, "Declined: " + allowed.Error.Message, 403), null);
			}
			// An allowed peer that connected to this app is kept under its identity, so any run can tell it
			if (connectedPeer == null) AddPeer(peer);

			if (goalName.StartsWith("!"))
			{
				return (await RuntimeCommand(goalName, parameters, peer, verified.Identity?.ToString(), engineRef, accessorRef, rootPath, peerHandlers), null);
			}

			string? receivedFolder = null;
			if (incoming.Count > 0)
			{
				string folderName = Guid.NewGuid().ToString("N");
				receivedFolder = Path.Join(rootPath, IncomingFolder, folderName);
				Directory.CreateDirectory(receivedFolder);

				var saved = new List<string>();
				foreach (var file in incoming)
				{
					string savedPath = Path.Join(receivedFolder, file.Name);
					Directory.CreateDirectory(Path.GetDirectoryName(savedPath)!);

					var current = file;
					string? receiveError = await Task.Run(() => ReceiveFile(stream, savedPath, current.Size, current.Sha256));
					if (receiveError != null) return (new TellAnswer(false, null, $"Declined: {file.Name}: {receiveError}", 400), receivedFolder);

					saved.Add(IncomingFolder + "/" + folderName + "/" + file.Name);
				}

				string? fileSignature = payload["fileSignature"]?.ToString();
				if (incoming.Count == 1 && !string.IsNullOrEmpty(fileSignature) && fileSignature.Length <= MaxSignatureFileBytes)
				{
					await File.WriteAllTextAsync(Path.Join(receivedFolder, incoming[0].Name) + SignatureFileExtension, fileSignature);
				}

				// The sender's own parameters stay as they were sent; what the runtime adds is under %request%.
				parameters[RequestParameter] = new Dictionary<string, object?> { ["files"] = saved };
			}

			parameters[ReservedKeywords.Identity] = verified.Identity;
			parameters["peer"] = peer;
			var run = await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath, new GoalToCallInfo(goalName, parameters));

			if (run.Error is Return ret)
			{
				return (new TellAnswer(true, IncomingCall.ReturnValue(ret), null, 200), receivedFolder);
			}
			if (run.Error != null) return (TellAnswer.Failed(run.Error), receivedFolder);

			return (new TellAnswer(true, null, null, 200), receivedFolder);
		}

		/// <summary>
		/// A command the runtime answers itself, after onIncoming allowed the peer:
		/// !output (a peer wrote out to this app) calls onOutput with %message%;
		/// !ask (a peer asked this app) calls onAsk with %question% and %callback%, without waiting for it, as the answer
		/// may take long; it is sent back by `answer %callback% with %answer%`;
		/// !answer (the answer to a question this app asked the peer) goes on with the goal that asked, from the ask step.
		/// </summary>
		private async Task<TellAnswer> RuntimeCommand(string command, Dictionary<string, object?> parameters, IrohPeer peer, string? identity,
			IEngine engineRef, IPLangContextAccessor accessorRef, string rootPath, PeerHandlers peerHandlers)
		{
			switch (command)
			{
				case OutputCommand:
				{
					if (peerHandlers.OnOutput == null) return new TellAnswer(false, null, "Declined: this app takes no output from peers (no `on output call` on its listen or connect)", 404);
					var call = new Dictionary<string, object?>(peerHandlers.OnOutput.Parameters)
					{
						["message"] = parameters.GetValueOrDefault("message"),
						["peer"] = peer,
						[ReservedKeywords.Identity] = identity
					};
					var run = await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath, new GoalToCallInfo(peerHandlers.OnOutput.Name, call));
					if (run.Error != null && run.Error is not Return && run.Error is not EndGoal) return TellAnswer.Failed(run.Error);
					return new TellAnswer(true, null, null, 200);
				}
				case AskCommand:
				{
					if (peerHandlers.OnAsk == null) return new TellAnswer(false, null, "Declined: this app answers no questions from peers (no `on ask call` on its listen or connect)", 404);
					var callback = parameters.GetValueOrDefault("callback")?.ToString();
					if (string.IsNullOrEmpty(callback)) return new TellAnswer(false, null, "Declined: the question has no callback", 400);
					var call = new Dictionary<string, object?>(peerHandlers.OnAsk.Parameters)
					{
						["question"] = parameters.GetValueOrDefault("question"),
						["callback"] = new IrohAskCallback(callback, peer),
						["peer"] = peer,
						[ReservedKeywords.Identity] = identity
					};
					var (_, _, error) = await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath, new GoalToCallInfo(peerHandlers.OnAsk.Name, call), waitForExecution: false);
					if (error != null) return TellAnswer.Failed(error);
					return new TellAnswer(true, null, null, 200);
				}
				case AnswerCommand:
					return await ResumeAsk(parameters, engineRef, accessorRef, rootPath);
				default:
					return new TellAnswer(false, null, $"Declined: {command} is not a command", 400);
			}
		}

		/// <summary>
		/// The answer to `ask user "..." to %peer%` came back: the callback is the one this app signed when it asked, so it is
		/// verified against this app's own identity, then the goal that asked runs again from the ask step, which reads the
		/// answer from the callback.
		/// </summary>
		private async Task<TellAnswer> ResumeAsk(Dictionary<string, object?> parameters, IEngine engineRef, IPLangContextAccessor accessorRef, string rootPath)
		{
			var callbackText = parameters.GetValueOrDefault("callback")?.ToString();
			var answer = parameters.GetValueOrDefault("answer");
			var identityModule = GetProgramModule<IdentityModule.Program>();
			var (callback, _, error) = await CallbackHelper.GetCallback(identityModule, callbackText);
			if (error != null) return new TellAnswer(false, null, "Declined: " + error.Message, error.StatusCode);
			if (callback == null) return new TellAnswer(false, null, "Declined: the callback is not valid", 400);

			var goal = engineRef.PrParser.GetAllGoals().FirstOrDefault(g => g.Hash == callback.CallbackInfo.GoalHash);
			if (goal == null) return new TellAnswer(false, null, $"Declined: the goal {callback.CallbackInfo.GoalName} that asked has changed or is gone", 410);

			string? answerText = answer switch
			{
				null => null,
				string s => s,
				JToken token => token.Type == JTokenType.String ? token.ToString() : token.ToString(Formatting.None),
				_ => JsonConvert.SerializeObject(answer)
			};
			var resumed = callback with { CallbackInfo = callback.CallbackInfo with { Answer = answerText } };

			var context = new PLangContext(MemoryStack.New(engineRef.Container, engineRef), engineRef, ExecutionMode.Console);
			context.Callback = resumed;
			context.CallStack.EnterGoal(goal);
			accessorRef.Current = context;
			using var origin = RunOrigin.App();
			var (_, _, runError) = await pseudoRuntime.RunGoal(engineRef, accessorRef, rootPath,
				new GoalToCallInfo(goal.GoalName) { Path = goal.RelativePrPath }, goal, waitForExecution: false);
			if (runError != null) return TellAnswer.Failed(runError);
			return new TellAnswer(true, null, null, 200);
		}

		[Description("Send the answer to a question a peer asked (%callback% in the goal of `on ask call`), e.g. `answer %callback% with %answer%`. The peer goes on with its goal from its ask step, with the answer")]
		[Example("answer %callback% with %answer%", "callback=%callback%, answer=%answer%")]
		public async Task<IError?> Answer(object callback, object? answer)
		{
			if (callback is not IrohAskCallback ask)
			{
				return new ProgramError($"{callback ?? "null"} is not a question from a peer (%callback% of an `on ask` goal)", goalStep, function);
			}
			var (_, error) = await Tell(ask.Peer, AnswerCommand, new Dictionary<string, object?> { ["callback"] = ask.Callback, ["answer"] = answer });
			return error;
		}

		private record IncomingFile(string Name, long Size, string Sha256);

		/// <summary>
		/// The files a command describes, `files` (a name with / for a file in a folder) or the older single `file`. Empty when
		/// it has none, null when a description is wrong. A name that is not a relative path inside the folder it is saved
		/// in is wrong.
		/// </summary>
		private static List<IncomingFile>? DescribedFiles(JObject payload)
		{
			var described = new List<IncomingFile>();
			var items = payload["files"] as JArray ?? (payload["file"] is JObject single ? new JArray(single) : new JArray());
			if (items.Count > MaxFilesInCommand) return null;

			foreach (var item in items)
			{
				string name = item["name"]?.ToString() ?? "";
				long size = item["size"]?.Value<long>() ?? -1;
				string? sha256 = item["sha256"]?.ToString()?.ToLowerInvariant();
				// The older single file is saved under its file name only.
				if (payload["files"] == null) name = Path.GetFileName(name);

				if (size < 0 || string.IsNullOrEmpty(sha256) || sha256.Length != 64) return null;
				var parts = name.Split('/');
				if (parts.Any(p => p.Length == 0 || p == "." || p == ".." || p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)) return null;

				described.Add(new IncomingFile(name, size, sha256));
			}
			if (described.GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Any(p => p.Count() > 1)) return null;
			return described;
		}

		private static string? ReceiveFile(IrohStream stream, string savedPath, long size, string expectedSha256)
		{
			using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
			using (var output = new FileStream(savedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				byte[] buffer = new byte[IrohConnection.ChunkBytes];
				long remaining = size;
				while (remaining > 0)
				{
					int read = stream.Read(buffer, (int)Math.Min(buffer.Length, remaining), ChunkTimeoutMilliseconds);
					if (read == 0) return "the file ended before all of it arrived";
					output.Write(buffer, 0, read);
					hash.AppendData(buffer, 0, read);
					remaining -= read;
				}
			}

			string actual = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
			return actual == expectedSha256 ? null : "the file does not match the sha256 in the signed command";
		}

		private static void RemoveOldReceivedFiles(string rootPath)
		{
			try
			{
				string folder = Path.Join(rootPath, IncomingFolder);
				if (!Directory.Exists(folder)) return;
				foreach (var old in Directory.GetDirectories(folder).Where(p => Directory.GetCreationTimeUtc(p) < DateTime.UtcNow.AddDays(-1)))
				{
					Directory.Delete(old, true);
				}
			}
			catch { }
		}

		private static string HashFile(string path)
		{
			using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
			return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream)).ToLowerInvariant();
		}

		public record TellRequest(string Signature, string Payload);
		public record TellAnswer(bool Ok, object? Result, string? Error, int StatusCode, string? ErrorKey = null)
		{
			// The error goes to another app, so sensitive values in it are hidden as in every other error that leaves the step.
			public string? Error { get; init; } = SensitiveValues.Redact(Error);

			/// <summary>A goal that failed: its message, status code and key go back, so the caller can handle it by key.</summary>
			public static TellAnswer Failed(IError error) => new(false, null, error.Message, error.StatusCode, error.Key);
		}
	}
}
