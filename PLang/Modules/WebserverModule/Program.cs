using AngleSharp.Io;
using CsvHelper;
using LightInject;
using Markdig.Syntax.Inlines;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Net.Http.Headers;
using NBitcoin.Secp256k1;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Building.Model;
using PLang.Building.Parsers;
using PLang.Container;
using PLang.Errors;
using PLang.Errors.AskUser;
using PLang.Errors.Runtime;
using PLang.Events;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Models;
using PLang.Modules.WebCrawlerModule.Models;
using PLang.Runtime;
using PLang.Services.OutputStream;
using PLang.Services.OutputStream.Messages;
using PLang.Services.OutputStream.Sinks;
using PLang.Utils;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO.Abstractions;
using System.IO.Compression;
using System.Net;
using System.Net.WebSockets;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using System.Threading.Tasks.Dataflow;

namespace PLang.Modules.WebserverModule;

[Description("Start webserver, add route, set certificate, read/write to Header, Cookie, send file to client")]
[Effect(Effects.None)]
public class Program : BaseProgram, IDisposable
{
	private readonly IEventRuntime eventRuntime;
	private readonly PrParser prParser;
	private readonly IPseudoRuntime pseudoRuntime;
	private readonly ProgramFactory programFactory;
	private readonly static List<WebserverProperties> listeners = new();
	internal static int ListenerCount => listeners.Count;
	// Used by `drain app`, which stops and disposes the host itself.
	internal static void ForgetListener(WebserverProperties webserver) => listeners.Remove(webserver);
	internal const string WebserverKeepAliveKind = KeepAliveKind;
	// The KeepAliveRegistry kind of a running webserver, from start until it is shut down.
	private const string KeepAliveKind = "Webserver";
	private bool disposed;


	public Program(IEventRuntime eventRuntime, PrParser prParser,
		IPseudoRuntime pseudoRuntime, Modules.ProgramFactory programFactory) : base()
	{
		this.eventRuntime = eventRuntime;
		this.prParser = prParser;
		this.pseudoRuntime = pseudoRuntime;
		this.programFactory = programFactory;

	}



	public async Task<long> GetNumberOfLiveConnections(int lastUpdatedInSeconds = 0)
	{
		if (listeners.Count == 0) return 0;

		if (lastUpdatedInSeconds <= 0)
		{
			return listeners.Sum(p => p.Engine.LiveConnections.Count);
		}

		int count = 0;
		foreach (var listener in listeners)
		{
			var conns = listener.Engine.LiveConnections.Where(a => a.Value.Updated > DateTime.Now.AddSeconds(-1 * lastUpdatedInSeconds));
			count += conns.Count();
		}

		return count;


	}

	public async Task<(Dictionary<string, object?>?, IError?)> GetRequestMetrics(string? since = null, int windowMinutes = 60)
	{
		var now = DateTime.UtcNow;
		var from = now.AddMinutes(-1 * Math.Clamp(windowMinutes, 1, RequestMetrics.Minutes));
		if (!string.IsNullOrWhiteSpace(since))
		{
			if (!DateTime.TryParse(since, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed))
			{
				return (null, new ProgramError($"since '{since}' is not a date", goalStep, function, StatusCode: 400));
			}
			from = parsed < now.AddMinutes(-1 * RequestMetrics.Minutes) ? now.AddMinutes(-1 * RequestMetrics.Minutes) : parsed;
		}
		return (RequestMetrics.Snapshot(from, now), null);
	}

	public async Task<(WebserverProperties?, IError?)> ShutdownWebserver(string webserverName)
	{
		var webserverInfo = listeners.FirstOrDefault(p => p.Name == webserverName);
		if (webserverInfo == null)
		{
			var error = await context.SystemSink.SendAsync(new TextMessage($"Webserver named '{webserverName}' does not exist"));
			return (webserverInfo, error);
		}

		await webserverInfo.Listener.StopAsync();
		// A stopped host cannot start again (restart builds a new one), so its services and Kestrel are freed now.
		webserverInfo.Listener.Dispose();

		listeners.Remove(webserverInfo);
		// The listener is already stopped, so the entry goes without disposing (Dispose would stop it again).
		// When nothing else keeps the app alive, the app ends.
		engine.KeepAliveRegistry.Remove(webserverInfo, KeepAliveKind, dispose: false);
		return (webserverInfo, null);
	}

	public async Task<(WebserverProperties?, IError?)> RestartWebserver(string webserverName = "default")
	{
		var (webserverInfo, error) = await ShutdownWebserver(webserverName);
		if (error != null) return (webserverInfo, error);

		if (webserverInfo == null) return (webserverInfo, null);

		return await StartWebserver(webserverInfo);

	}

	public virtual void Dispose()
	{
		if (this.disposed)
		{
			return;
		}

		this.disposed = true;
	}

	protected virtual void ThrowIfDisposed()
	{
		if (this.disposed)
		{
			throw new ObjectDisposedException(this.GetType().FullName);
		}
	}


	[Description("Default Methods=[\"GET\"]")]
	public record RequestProperties(List<string> Methods, long? MaxContentLengthInBytes = null, bool SignedRequestRequired = false)
	{
	}
	public record ResponseProperties(string ContentType = "text/html", string ResponseEncoding = "utf-8")
	{
		// a built step can hold "" where the step names neither: that is the default, not an encoding
		public string ContentType { get; init; } = string.IsNullOrWhiteSpace(ContentType) ? "text/html" : ContentType;
		public string ResponseEncoding { get; init; } = string.IsNullOrWhiteSpace(ResponseEncoding) ? "utf-8" : ResponseEncoding;
	}

	[Example("start webserver on port 8091, reuse port", "Port=8091, ReusePort=true")]
	public record WebserverProperties(string Name = "default", string Host = "*", int Port = 8080,
		RequestProperties? DefaultRequestProperties = null, ResponseProperties? DefaultResponseProperties = null,
		GoalToCallInfo? OnStart = null, GoalToCallInfo? OnShutdown = null,
		GoalToCallInfo? OnRequestBegin = null, GoalToCallInfo? OnRequestEnd = null,
		GoalToCallInfo? OnGoalRequestBegin = null, GoalToCallInfo? OnGoalRequestEnd = null,
		GoalToCallInfo? OnPollStart = null, GoalToCallInfo? OnPollRefresh = null, GoalToCallInfo? OnPollEnd = null,
		bool RedirectWwwToApex = false,
		[property: Description("Set true when the step says `reuse port`, e.g. `- start webserver on port 8091, reuse port` gives Port=8091, ReusePort=true. The listening socket is bound with SO_REUSEPORT so that another process can listen on the same port at the same time (Linux only, ignored on Windows). Leave false otherwise")]
		bool ReusePort = false
		)
		: IDisposable
	{
		[LlmIgnore]
		public IHost Listener { get; set; }

		[LlmIgnore]
		public List<Routing> Routings { get; set; } = new();

		[LlmIgnore]
		public X509Certificate2? Certificate { get; set; }

		// Without LlmIgnore the builder treats Engine as a value the step must supply and every
		// new `start webserver` step fails to build with "is missing required value(s): Engine".
		// It is infrastructure the runtime sets, like Listener and Routings above.
		[LlmIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		[Newtonsoft.Json.JsonIgnore]
		public IEngine Engine { get; set; }

		public void Dispose()
		{
			Console.WriteLine($"Shutting down {Host}:{Port}");
			this.Listener.StopAsync();
		}
	}

	public async Task<(WebserverProperties?, IError?)> StartWebserver(WebserverProperties webserverProperties)
	{
		if (listeners.FirstOrDefault(p => p.Name == webserverProperties.Name) != null)
		{
			throw new RuntimeException($"Webserver '{webserverProperties.Name}' already exists. Give it a different name");
		}

		if (listeners.FirstOrDefault(p => p.Port == webserverProperties.Port) != null)
		{
			throw new RuntimeException($"Port {webserverProperties.Port} is already in use. Select different port to run on, e.g.\n-Start webserver, port 4687");
		}

		var assembly = Assembly.GetAssembly(this.GetType());
		string version = assembly!.GetName().Version!.ToString();

		var requestProperties = TypeHelper.SetProperties(webserverProperties.DefaultRequestProperties);
		var responseProperties = TypeHelper.SetProperties(webserverProperties.DefaultResponseProperties);
		webserverProperties = webserverProperties with { DefaultRequestProperties = requestProperties, DefaultResponseProperties = responseProperties };

		/*
		var webserverContainer = new ServiceContainer();
		webserverContainer.RegisterForPLangWebserver(goalStep, this.engine, context);
		
		var webserverEngine = webserverContainer.GetInstance<IEngine>();
		webserverEngine.Init(webserverContainer);
		webserverEngine.Name = "WebserverEngine";
		webserverEngine.UserSink = engine.UserSink;
		webserverEngine.SystemSink = engine.SystemSink;
		*/
		context.CallStack.CurrentFrame.AddVariable(webserverProperties);

		//engine.ChildEngines.Add(webserverEngine);

		// The webserver runs as long as the app, so its requests are served on the app's root engine. A webserver
		// started from a goal that runs on a rented engine (a web request, a "dont wait" or scheduled goal) must not
		// keep that engine: it goes back to the pool when the goal ends, is rented by others, and CleanupEngines
		// disposes it, after which every request to this webserver failed.
		var appEngine = engine;
		while (appEngine.ParentEngine != null) appEngine = appEngine.ParentEngine;
		var appContainer = appEngine.Container;
		var appEventRuntime = appEngine.GetEventRuntime();
		var appLogger = appContainer.GetInstance<ILogger>();

		RequestHandler requestHandler = new RequestHandler(goalStep, appLogger, appEngine.FileSystem, appContainer.GetInstance<Modules.IdentityModule.Program>(), appContainer.GetInstance<PrParser>());

		if (webserverProperties.OnStart != null)
		{
			var (_, error) = await engine.RunGoal(webserverProperties.OnStart, goal, context);
			if (error != null) return (webserverProperties, error);
		}


		// Pin the culture the webserver started with and set it on every request. `set culture` has to
		// write CultureInfo.DefaultThreadCurrentCulture to survive from one goal step to the next, and
		// that is process wide, so without this a scheduled goal changes number and date formatting for
		// every visitor until the next restart.
		var webserverCulture = CultureInfo.CurrentCulture;

		// At most this many requests run goals at the same time; the rest wait here, with await,
		// for a slot. Every request in flight holds an engine, and an engine is a ServiceContainer
		// whose LightInject code is compiled per container (about 4 MB that only a full cleanup
		// gives back). Measured on rafbokin at 100 requests a second without a limit: 970 engines
		// and 4.2 GB, then the process died.
		// The limit is about engines and memory, not CPU: a request waiting on an outside service
		// (payment, mail, LLM) holds its slot, so it is well above the core count.
		// A request that waits longer than PLANG_REQUEST_QUEUE_TIMEOUT_SECONDS gets 503.
		// Override with PLANG_MAX_CONCURRENT_REQUESTS (default 64) and
		// PLANG_REQUEST_QUEUE_TIMEOUT_SECONDS (default 2).
		// The queue timeout was 10 s, and with it the server did not come back from a short
		// overload while traffic continued. Measured on rafbokin, mixed pages at 100 requests a
		// second: a 1-3 s hiccup (a long GC, an engine build burst, another process taking the
		// CPU; reproduced with a 3 s SIGSTOP) filled the 64 slots, the queue grew to 600, and
		// from then on the server answered only 40-70 requests a second for as long as the load
		// lasted (30-90 s and more): every request now lived 10 s instead of 30 ms, its objects
		// survived into the older GC generations, GC pause went from 15% to 30-46% of the time
		// and the CPU sat at about one core, so the backlog never drained and most answers were
		// a 503 after 10 s. No lock or slot was stuck: everything recovered once the load stopped.
		// With 2 s the same hiccup costs a few seconds of 503s and the server recovers within
		// 10-15 s under the same load. A request that would have waited longer than 2 s for a
		// slot would mostly have been answered too late to be useful anyway.
		var maxConcurrentRequests = int.TryParse(Environment.GetEnvironmentVariable("PLANG_MAX_CONCURRENT_REQUESTS"), out var configuredMax) && configuredMax > 0
			? configuredMax
			: 64;
		var requestQueueTimeout = TimeSpan.FromSeconds(int.TryParse(Environment.GetEnvironmentVariable("PLANG_REQUEST_QUEUE_TIMEOUT_SECONDS"), out var configuredTimeout) && configuredTimeout > 0
			? configuredTimeout
			: 2);
		var requestGate = new SemaphoreSlim(maxConcurrentRequests, maxConcurrentRequests);

		var builder = Host.CreateDefaultBuilder()
			.ConfigureLogging(l => l.ClearProviders())
			.ConfigureWebHostDefaults(web =>
			{

				web.UseKestrel(k =>
				{
					if (webserverProperties.Host == "localhost")
					{
						k.Listen(IPAddress.Loopback, webserverProperties.Port, l =>
						{
							l.Protocols = HttpProtocols.Http1AndHttp2;
							if (webserverProperties.Certificate != null)
							{
								l.UseHttps(webserverProperties.Certificate);
							}
						});

						k.Listen(IPAddress.IPv6Loopback, webserverProperties.Port, l =>
						{
							l.Protocols = HttpProtocols.Http1AndHttp2;
							if (webserverProperties.Certificate != null)
							{
								l.UseHttps(webserverProperties.Certificate);
							}
						});
					}
					else
					{


						IPAddress address = (webserverProperties.Host == "*") ? IPAddress.Any : IPAddress.TryParse(webserverProperties.Host, out var ip) ? ip : IPAddress.Any;
						k.Listen(address, webserverProperties.Port, l =>
						{
							l.Protocols = HttpProtocols.Http1AndHttp2AndHttp3;
							if (webserverProperties.Certificate != null)
							{
								l.UseHttps(webserverProperties.Certificate);
							}
						});
					}

					k.AddServerHeader = false;
				});
				web.ConfigureServices(s =>
				{
					s.AddSingleton(webserverProperties);
					if (webserverProperties.ReusePort)
					{
						ReusePortSocket.Enable(s);
						var warning = ReusePortSocket.QueuedConnectionsLostOnCloseWarning();
						if (warning != null) logger.LogWarning(warning);
					}
					s.AddResponseCompression(o =>
					{
						o.EnableForHttps = true;
						o.Providers.Add<GzipCompressionProvider>();
						o.Providers.Add<BrotliCompressionProvider>();
						o.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
						{
							"application/x-ndjson"
						});
					});
					s.Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
					s.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
				});

				web.Configure(app =>
				{
					app.Use(async (ctx, next) =>
					{
						// While the app drains, an HTTP/1.x answer tells the client to close the connection, so its next request
						// opens a new connection (to the process taking over) instead of being sent on one that is about to close.
						// HTTP/2 and 3 get GOAWAY from Kestrel when it stops.
						// Checked when the answer starts, so a request that came in just before the drain also gets it.
						if (!HttpProtocol.IsHttp2(ctx.Request.Protocol) && !HttpProtocol.IsHttp3(ctx.Request.Protocol))
						{
							ctx.Response.OnStarting(() =>
							{
								if (RuntimeMode.Draining) ctx.Response.Headers.Connection = "close";
								return Task.CompletedTask;
							});
						}
						await next();
					});
					app.UseForwardedHeaders();
					if (webserverProperties.RedirectWwwToApex)
					{
						// Two hostnames are two origins, so localStorage, IndexedDB and therefore the
						// plang identity do not follow the visitor from www to the apex. A user who
						// browsed on www and came back from a payment gateway on the apex arrived as a
						// stranger with a second identity. Canonicalise before any goal runs.
						app.Use(async (ctx, next) =>
						{
							var host = ctx.Request.Host;
							if (host.HasValue && host.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
							{
								var apex = host.Host.Substring(4);
								var authority = host.Port.HasValue ? $"{apex}:{host.Port.Value}" : apex;
								var target = $"{ctx.Request.Scheme}://{authority}{ctx.Request.PathBase}{ctx.Request.Path}{ctx.Request.QueryString}";
								ctx.Response.Redirect(target, permanent: true);
								return;
							}
							await next();
						});
					}
					if (webserverProperties.Certificate != null)
					{
						app.UseHttpsRedirection();
					}
					app.UseResponseCompression();
					app.Run(async httpContext =>
					{
						CultureInfo.CurrentCulture = webserverCulture;
						CultureInfo.CurrentUICulture = webserverCulture;

						IEngine? requestEngine = null;
						IError? error = null;
						bool poll = false;
						string? identity = null;
						HttpSink? pageSink = null;
						bool hasRequestSlot = false;


						Stopwatch stopwatch = Stopwatch.StartNew();
						try
						{
							appLogger.LogInformation(" ---------- Request Starts ({0}) ---------- {1}", httpContext.Request.Path.Value, stopwatch.ElapsedMilliseconds);

							try
							{
								hasRequestSlot = await requestGate.WaitAsync(requestQueueTimeout, httpContext.RequestAborted);
							}
							catch (OperationCanceledException)
							{
								// The client gave up while waiting for a slot, there is nobody to answer.
								return;
							}
							if (!hasRequestSlot)
							{
								httpContext.Response.StatusCode = 503;
								httpContext.Response.Headers.RetryAfter = "5";
								return;
							}

							requestEngine = await appEngine.RentAsync(goalStep);
							requestEngine.Name = "RequestEngine_" + httpContext.Request.Path.Value;


							var memoryStack = MemoryStack.New(appContainer, requestEngine);
							var msa = appContainer.GetInstance<IMemoryStackAccessor>();
							msa.Current = memoryStack;

							PLangContext context = new(memoryStack, requestEngine, ExecutionMode.HttpRequest);


							var contextAccessor = appContainer.GetInstance<IPLangContextAccessor>();
							contextAccessor.Current = context;
							context.HttpContext = httpContext;
							context.Items.AddOrReplace("!IsHttp", true);

							AddToCallStack(requestEngine, httpContext.Request.Path.Value ?? "RequestStart");

							var httpOutputSink = new HttpSink(context, webserverProperties, appEngine.LiveConnections);
							pageSink = httpOutputSink;
							context.UserSink = httpOutputSink;
							context.SystemSink = appEngine.SystemSink;
							(poll, identity, error) = await requestHandler.HandleRequestAsync(requestEngine, context, webserverProperties);

							// StatelessCallbackError is IErrorHandled, so the branch below never saw it and an
							// expired form answer got an empty 200: the answer vanished without a word. It carries
							// a freshly signed callback, so the user only has to submit again.
							// A form past its own timeout is refused on purpose, it is not a fault to log.
							if (error is StatelessCallbackError || error?.Key == "CallbackExpired" || error?.Key == "CallbackUsed")
							{
								if (!httpContext.Response.HasStarted)
								{
									httpContext.Response.StatusCode = error.StatusCode;
									var encoding = Encoding.GetEncoding(webserverProperties.DefaultResponseProperties.ResponseEncoding);
									httpContext.Response.ContentType = $"{webserverProperties.DefaultResponseProperties.ContentType}; charset={encoding.BodyName}";
								}
								await context.UserSink.SendAsync(new ErrorMessage(error.Message, error.Key, "error", error.StatusCode, Callback: (error as StatelessCallbackError)?.Callback));
								return;
							}

							if (error != null && error is not IErrorHandled)
							{
								if (!httpContext.Response.HasStarted)
								{
									httpContext.Response.StatusCode = error.StatusCode;
									// The error is written by the request's sink, so it goes out in the sink's format, e.g. plain json on a json route.
									httpContext.Response.ContentType = httpOutputSink.ContentType;
								}
								// An error the app threw (`throw error "Not allowed", 403`) goes to `on app error` like any other, so
								// the app decides what the visitor sees. A handler that wrote the answer has answered; one that wrote
								// nothing (it only logged) leaves the thrown message to go out, with its target and the form's new
								// callback. A user error the handler threw goes out in place of the original.
								var thrown = error;
								(_, error) = await requestEngine.GetEventRuntime().AppErrorEvents(error);
								if (error == null && thrown is UserInputError { ErrorMessage: not null } && !httpContext.Response.HasStarted && !httpOutputSink.PageStarted) error = thrown;
								if (error == null || error is IErrorHandled) return;
								if (error is UserInputError uie && uie.ErrorMessage != null)
								{
									if (!httpContext.Response.HasStarted) httpContext.Response.StatusCode = uie.StatusCode;
									var sink = context.GetSink(uie.ErrorMessage.Actor ?? "user");
									await sink.SendAsync(uie.ErrorMessage);
									return;
								}

								if (error != null)
								{

									try
									{
										string content = (context.ShowErrorDetails) ? error.ToString()! : error.Message;
										var errorMessage = new ErrorMessage(content, error.Key, "error", error.StatusCode);
										await context.UserSink.SendAsync(errorMessage);
									}
									catch (Exception ex)
									{
										//AppError had error, this is a critical thing and should not happen
										//So we write the error to the console as last resort.	

										string strError = error.ToString();
										Console.WriteLine(" ---- Could not write error to output stream - Critical Error  ---- ");
										Console.WriteLine(strError);
										Console.WriteLine(" ---- Critical Error  ---- ");
									}

								}
							}
							else
							{
								if (!httpContext.Response.HasStarted)
								{
									httpContext.Response.StatusCode = 200;
								}
							}
						}
						catch (Exception ex)
						{
							// Nothing has answered the request: without a status it would go out as an empty 200.
							try
							{
								if (!httpContext.Response.HasStarted) httpContext.Response.StatusCode = 500;
							}
							catch { }
							Console.WriteLine(" ---- Request failed  ----");
							Console.WriteLine(ex);
							Console.WriteLine(" ---- Request failed  ----");
							try
							{
								// something bad happend, write error using the original app engine
								(_, error) = await appEventRuntime.AppErrorEvents(new ExceptionError(ex, ex.Message, goal, goalStep));
								if (error != null)
								{
									//AppError had error, this is a critical thing and should not happen
									//So we write the error to the console as last resort.								
									Console.WriteLine(" ---- Critical Error(1)  ---- ");
									Console.WriteLine(error);
									Console.WriteLine(" ---- Critical Error(1)  ---- ");
								}
							}
							catch (Exception ex2)
							{
								try
								{
									Console.WriteLine(" ---- Critical Exception(2)  ---- AppError events failed on the exception above");
									Console.WriteLine(ex2);
									Console.WriteLine(" ---- Critical Exception(2)  ---- ");
								} catch
								{
									Console.WriteLine(" ---- Exception on that(2)  ---- ");
								}
							}
						}
						finally
						{
							try
							{
								if (pageSink != null) await pageSink.FlushPageAsync();
							}
							catch (Exception ex)
							{
								Console.WriteLine(ex);
							}

							try
							{
								var status = httpContext.Response.StatusCode;
								var kind = httpContext.Items["!metrics.kind"] as string;
								if (poll) kind = RequestMetrics.KindPoll;
								else if (kind == null && status >= 400 && status != 404 && status != 415) kind = RequestMetrics.KindGoal;
								else if (kind == null || kind == "general") kind = (status == 404 || status == 415) ? RequestMetrics.KindNotFound : RequestMetrics.KindStatic;
								var route = kind == RequestMetrics.KindNotFound ? "not_found" : kind == RequestMetrics.KindStatic ? "static" : httpContext.Items["!metrics.route"] as string;
								RequestMetrics.Record(kind, route, status, stopwatch.Elapsed.TotalMilliseconds, DateTime.UtcNow);
							}
							catch
							{
							}

							if (requestEngine != null)
							{
								appEngine.Return(requestEngine, true);
							}
							if (hasRequestSlot) requestGate.Release();

							appLogger.LogInformation(" ---------- Request Done ({0}) ---------- {1}", httpContext.Request.Path.Value, stopwatch.ElapsedMilliseconds);

						}

						if (poll)
						{
							await DoPoll(httpContext, identity, appEngine, webserverProperties);
						}
					});

				});
			});

		var app = builder.Build();


		webserverProperties.Listener = app;
		webserverProperties.Engine = appEngine;

		await app.StartAsync();

		listeners.Add(webserverProperties);

		logger.LogDebug($"Listening on {webserverProperties.Host}:{webserverProperties.Port}...");
		Console.WriteLine($" - Listening on {webserverProperties.Host}:{webserverProperties.Port}...");

		KeepAlive(webserverProperties, KeepAliveKind, $"{webserverProperties.Name} {webserverProperties.Host}:{webserverProperties.Port}");

		return (webserverProperties, null);
	}

	private async Task DoPoll(HttpContext context, string? identity, IEngine webserverEngine, WebserverProperties webserverProperties)
	{
		if (string.IsNullOrEmpty(identity)) return;

		var response = context.Response;

		try
		{
			var payload = JsonConvert.SerializeObject("ping");
			var buffer = Encoding.UTF8.GetBytes(Environment.NewLine + payload + Environment.NewLine);

			var ct = context.RequestAborted;
			await response.StartAsync(ct);

			var gate = ResponseWriteLock.For(response);
			while (!ct.IsCancellationRequested)
			{
				await gate.WaitAsync(ct);
				try
				{
					await response.Body.WriteAsync(buffer, 0, buffer.Length, ct);
					await response.Body.FlushAsync(ct);
				}
				finally
				{
					gate.Release();
				}
				await Task.Delay(TimeSpan.FromSeconds(20), ct);
			}

			if (ct.IsCancellationRequested)
			{
				int b = 0;
			}

		}
		catch (OperationCanceledException)
		{
			webserverEngine.LiveConnections.Remove(identity, out _);
			if (webserverProperties.OnPollEnd != null)
			{
				//run onpoll end
			}
		}
		catch (Exception ex)
		{
			webserverEngine.LiveConnections.Remove(identity, out _);
			if (webserverProperties.OnPollEnd != null)
			{
				//run onpoll end
			}
			Console.WriteLine(ex);
		}
		finally
		{
			try { await response.CompleteAsync(); }
			catch (Exception ex)
			{

				int i = 0;
			}
		}
	}

	public async Task<IError?> SetCertificate(string permFilePath, string? privateKeyFile = null)
	{
		
		var webserver = context.CallStack.CurrentFrame.GetVariable<WebserverProperties>();
		Console.WriteLine($"Have webserver: {webserver}");
		if (webserver == null)
		{
			return new ProgramError("You can only set certificate on start of webserver", goalStep,
				FixSuggestion: @"Add on start to call a goal, e.g. `- start webserver, on start call OnStartingWebserver`, then in in the OnStartingWebserver goal add each route, e.g.
```plang
OnStartingWebserver
- set certificate, ""premFile.pem"", ""privatekey.pem""
```


");
		}
		if (!string.IsNullOrEmpty(permFilePath))
		{
			if (!File.Exists(permFilePath))
			{
				return new ProgramError($"Could not find {permFilePath}");
			}
		}
		if (!string.IsNullOrEmpty(privateKeyFile))
		{
			if (!File.Exists(privateKeyFile))
			{
				return new ProgramError($"Could not find {privateKeyFile}");
			}
		}

		var cert = X509Certificate2
		   .CreateFromPemFile(permFilePath, privateKeyFile);
		webserver.Certificate = cert;

		Console.WriteLine("Loaded CERT");
		return null;
	}

	// Type used to be required on the record, so the builder filled it with System.String for a
	// placeholder the path gives no type for, in 5 builds out of 12. BuildRoute reads the type out
	// of the path itself, e.g. %id%(number), and only when the field is still empty: a type the
	// builder invented would keep the one the path states from ever being recorded.
	public record ParamInfo(string Name, string VariableOrValue,
		[property: Description("Only when the path writes the type in parentheses after the placeholder, e.g. /user/%id%(number) gives number. A placeholder with no parentheses has no type, so leave it unset")]
		string? Type = null,
		string? RegexValidation = null, string? ErrorMessage = null, object? DefaultValue = null);
	public record GoalToCallWithParamInfo(string Name, List<ParamInfo> Parameters);
	public record Routing(string Path, Route Route, RequestProperties RequestProperties, ResponseProperties ResponseProperties);
	public record Route(Regex PathRegex, Dictionary<string, string>? QueryMap, GoalToCallInfo Goal, List<ParamInfo> ParamInfos);

	[Description("Add route to webserver. When goalToCall is null, use the path parameter in the response to created instance of goalToCall using the path paramter as GoalToCallInfo.Name")]
	[Example("add route /admin, call /admin/Overview",
		@"path=""/admin"", pathParameters=[], goalToCall={""Name"":""/admin/Overview""}, requestProperties=null")]
	[Example(@"add route ""/admin/crm/vendor/%id%(number)"", [get, post], call /admin/crm/Vendor",
		@"path=""/admin/crm/vendor/%id%(number)"", pathParameters=[{""Name"":""id"",""VariableOrValue"":""%id%"",""Type"":""number""}], goalToCall={""Name"":""/admin/crm/Vendor""}, requestProperties={""Methods"":[""GET"",""POST""]}")]
	[Example("add route /admin/idea, post, max content length 8mb, call /admin/Idea",
		@"path=""/admin/idea"", pathParameters=[], goalToCall={""Name"":""/admin/Idea""}, requestProperties={""Methods"":[""POST""],""MaxContentLengthInBytes"":8388608}")]
	// The path here is deliberately unlike anything an app would write. An earlier version used
	// /admin/dev/chat/%id%(number)/archive, which is a real route in one app, and the model then
	// answered that step by retrieving this example instead of reading it, carrying goalId=%id%
	// onto three steps that never mention it.
	// A json route answers with what its goal writes as plain json (an object written out is the body), not the message
	// envelope a client gets when it asks for application/json on another route.
	[Example("add route /zoo/feed, content type application/json, call /zoo/Feed",
		@"path=""/zoo/feed"", pathParameters=[], goalToCall={""Name"":""/zoo/Feed""}, responseProperties={""ContentType"":""application/json""}")]
	[Example("add route /shop/%sku%/review, call /shop/Review productSku=%sku%",
		@"path=""/shop/%sku%/review"", pathParameters=[{""Name"":""sku"",""VariableOrValue"":""%sku%""}], goalToCall={""Name"":""/shop/Review"",""Parameters"":{""productSku"":""%sku%""}}")]
	public async Task<IError?> AddRoute([HandlesVariable] string path, List<ParamInfo> pathParameters, GoalToCallInfo goalToCall,
		RequestProperties? requestProperties = null, ResponseProperties? responseProperties = null)
	{
		// While the webserver starts it sits on the call stack. After that a goal may still add or
		// change a route, e.g. a dev tool that rebuilt the routes file, so fall back to the running
		// webserver. Ordinary apps have one, and it is named default.
		var webserverInfo = context.CallStack.CurrentFrame.GetVariable<WebserverProperties>()
			?? listeners.FirstOrDefault(p => p.Name == "default")
			?? listeners.FirstOrDefault();
		if (webserverInfo == null)
		{
			return new ProgramError("No webserver is running to add the route to", goalStep,
				FixSuggestion: @"Start a webserver and add routes from its on start goal, e.g. `- start webserver, on start call AddRoutes`, then in the AddRoutes goal add each route, e.g.
```plang
AddRoutes
- add route ""/user"", call goal User
- add route ""/cart"", call goal Cart
```
");
		}

		requestProperties = TypeHelper.SetProperties(requestProperties);
		responseProperties = TypeHelper.SetProperties(responseProperties);

		if (goalToCall == null)
		{
			var goal = prParser.GetAllGoals().FirstOrDefault(p => p.RelativeGoalPath.Replace(".goal", "").Equals(path, StringComparison.OrdinalIgnoreCase));
			if (goal == null) return new ProgramError($"Could not find goal {path}.goal");

			goalToCall = new GoalToCallInfo(goal.GoalName)
			{
				Path = goal.RelativePrPath
			};
		}

		var route = BuildRoute(path, pathParameters, goalToCall);
		var routing = new Routing(path, route, requestProperties, responseProperties);

		// The same route added twice replaces the earlier one, so a routes goal can be run again after
		// it changed and every route updates itself. Same path and same methods is the same route.
		var index = webserverInfo.Routings.FindIndex(r => r.Path == path && SameMethods(r.RequestProperties, requestProperties));
		if (index >= 0)
		{
			webserverInfo.Routings[index] = routing;
		}
		else
		{
			webserverInfo.Routings.Add(routing);
		}

		return null;
	}



	private static bool SameMethods(RequestProperties? a, RequestProperties? b)
	{
		var am = a?.Methods ?? new List<string>();
		var bm = b?.Methods ?? new List<string>();
		return am.Count == bm.Count && !am.Except(bm, StringComparer.OrdinalIgnoreCase).Any();
	}

	private Program.Route BuildRoute(string pattern, List<ParamInfo> paramInfos, GoalToCallInfo goal)
	{
		// split path / query
		var queryMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		var qm = pattern.IndexOf('?', StringComparison.Ordinal);
		var pathPart = qm >= 0 ? pattern[..qm] : pattern;
		var queryPart = qm >= 0 ? pattern[(qm + 1)..] : null;

		// build path regex
		var regex = new StringBuilder("^");
		for (int i = 0; i < pathPart.Length;)
		{
			if (pathPart[i] == '%')
			{
				var j = pathPart.IndexOf('%', i + 1);
				var name = pathPart[(i + 1)..j].Replace(".", "__dot__");
				regex.Append($"(?<{name}>[^/?&]+)");   // stop at / ? & or - (hyphen safe)
				i = j + 1;

				// the user writes the type inline, /user/%id%(number). the type belongs
				// to the ParamInfo, it is not part of the path and must not be escaped
				// into the regex, where it would never match.
				if (i < pathPart.Length && pathPart[i] == '(')
				{
					var close = pathPart.IndexOf(')', i + 1);
					if (close > i)
					{
						var type = pathPart[(i + 1)..close];
						var param = paramInfos.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
						if (param != null && string.IsNullOrEmpty(param.Type))
						{
							paramInfos[paramInfos.IndexOf(param)] = param with { Type = type };
						}
						i = close + 1;
					}
				}
			}
			else
			{
				regex.Append(Regex.Escape(pathPart[i].ToString()));
				i++;
			}
		}
		regex.Append(@"\/?$");

		// collect query placeholders: q=%q%  =>  "q" ↦ "q"
		if (queryPart != null)
		{
			foreach (var kv in queryPart.Split('&', StringSplitOptions.RemoveEmptyEntries))
			{
				var pair = kv.Split('=', 2);
				if (pair.Length == 2 && pair[1].StartsWith('%') && pair[1].EndsWith('%'))
					queryMap[pair[0]] = pair[1][1..^1]; // strip %
			}
		}

		return new Program.Route(new Regex(regex.ToString(),
								   RegexOptions.Compiled | RegexOptions.IgnoreCase),
						 queryMap.Count == 0 ? null : queryMap,
						 goal, paramInfos);
	}

	public record CertInfo(string FileName, string Password);

	public async Task<IError?> SetSelfSignedCertificate()
	{
		var webserver = context.CallStack.CurrentFrame.GetVariable<WebserverProperties>();
		if (webserver == null)
		{
			return new ProgramError("You can only set certificate on start of webserver", goalStep,
				FixSuggestion: @"Add on start to call a goal, e.g. `- start webserver, on start call OnStartingWebserver`, then in in the OnStartingWebserver goal add each route, e.g.
```plang
OnStartingWebserver
- set self signed cert
```


");
		}
		var certHelper = container.GetInstance<ICertHelper>();
		var certResult = certHelper.GetOrCreateCert(null);
		if (certResult.Error != null) return certResult.Error;

		webserver.Certificate = certResult.Certificate;
		return null;
	}

	public async Task<IError?> Redirect(string url, bool permanent = false, bool preserveMethod = false)
	{
		var os = context.UserSink;
		if (os is HttpSink hos)
		{
			(var response, var isFlushed, var error) = hos.GetResponse();
			if (response != null)
			{
				// A signed request from the plang client gets the redirect as a message it acts on. A signed page load (the
				// service worker signs navigations, the answer is html) is shown by the browser as it is: a message there was
				// a bare page waiting for a client that is not loaded, a blank page. It gets a real redirect.
				bool isPageLoad = hos.ContentType.Contains("html", StringComparison.OrdinalIgnoreCase);
				if (!string.IsNullOrEmpty(context.Identity) && !(isPageLoad && !isFlushed && !response.HasStarted))
				{
					var executeMessage = new ExecuteMessage("redirect", url);
					var sink = context.GetSink(executeMessage.Actor);
					error = await sink.SendAsync(executeMessage);
					if (error != null) return error;
				}
				else if (!isFlushed && !response.HasStarted)
				{
					response.Redirect(url, permanent, preserveMethod);
					await response.Body.FlushAsync();
					await response.CompleteAsync();
					hos.IsComplete = true;
				}
			}
		}

		var topGoal = goal;
		int counter = 0;
		while (topGoal.ParentGoal != null)
		{
			topGoal = topGoal.ParentGoal;
			if (counter++ > 100)
			{
				Console.WriteLine($"To deep: Webserver.Redirect - goalName: {topGoal.GoalName}");
				break;
			}
		}


		return new EndGoal(true, topGoal, goalStep, "Redirect", StatusCode: 302, Levels: 999);
		/*
		if (HttpContext == null)
		{
			return new ProgramError("Header has been sent to browser. Redirect cannot be sent after that.", StatusCode: 500);
		}
		if (HttpContext.Response.HasStarted) return new ProgramError("Header has been sent to browser. Redirect cannot be sent after that.", StatusCode: 500);

		HttpContext.Response.Redirect(url, permanent, preserveMethod);
		await HttpContext.Response.Body.FlushAsync();
		*/

	}

	public async Task WriteToResponseHeader(Dictionary<string, object> headers)
	{
		if (HttpContext == null)
		{
			throw new HttpListenerException(500, "Context is null. Start a webserver before calling me.");
		}
		foreach (var header in headers)
		{
			if (header.Value == null) continue;
			HttpContext.Response.Headers.TryAdd(header.Key, header.Value.ToString());
		}
	}

	[Description("Returns the ip address of the connection. headerKey should be null unless specified by user (e.g. X-Forwarded-For when the app runs behind a proxy); then the value of that header is returned")]
	public async Task<string?> GetUserIp(string? headerKey = null)
	{
		if (HttpContext == null) return null;

		if (headerKey != null)
		{

			if (HttpContext.Request.Headers.TryGetValue(headerKey, out var value))
			{
				return value;
			}
		}
		// The address of the connection. The Host header is what the client typed in the url, not where it is, and any client can set it.
		return HttpContext.Connection.RemoteIpAddress?.ToString();
	}

	public async Task<string> GetRequestHeader(string key)
	{
		if (HttpContext == null)
		{
			throw new HttpListenerException(500, "Context is null. Start a webserver before calling me.");
		}

		string? headerValue = HttpContext.Request.Headers[key];
		if (headerValue != null) return headerValue;

		headerValue = HttpContext.Request.Headers[key.ToUpper()];
		if (headerValue != null) return headerValue;

		headerValue = HttpContext.Request.Headers[key.ToLower()];
		if (headerValue != null) return headerValue;

		return "";
	}

	string missingHttpContextFixSuggestion = @"This can only be called in a web request, e.g. `- start webserver
- add route /, call Frontpage

Frontpage
- get cookie 'name', write to %cookieValue%
";
	public async Task<(object?, IError?)> GetCookie(string name)
	{
		(var value, var error) = await GetCookieRaw(name);
		if (error != null) return (value, error);

		if (!JsonHelper.IsJson(value, out object? parsedObj)) return (value, null);

		try
		{
			List<ObjectValue> values = new();
			var obj = JObject.Parse(value);
			foreach (var property in obj.Properties())
			{
				values.Add(new ObjectValue(property.Name, property.Value));
			}
			return (values, null);
		}
		catch
		{
			return (value, null);
		}

		return (value, null);
	}
	public async Task<(string?, IError?)> GetCookieRaw(string name)
	{
		if (HttpContext == null) return (null, new ProgramError("HttpContext is empty. Is this being called during a web request?",
			FixSuggestion: missingHttpContextFixSuggestion));


		HttpContext.Request.Cookies.TryGetValue(name, out var value);

		return (value, null);
	}
	public async Task<IError?> WriteVariablesToCookie(string name, List<ObjectValue> values, int expiresInSeconds = 60 * 60 * 24 * 7)
	{
		var jobj = new JObject();
		foreach (var value in values)
		{
			jobj[value.Name] = JToken.FromObject(value.Value);
		}
		return await WriteCookie(name, jobj.ToString(), expiresInSeconds);
	}
	public async Task<IError?> WriteCookie(string name, string value, int expiresInSeconds = 60 * 60 * 24 * 7)
	{
		CookieOptions options = new();
		options.Expires = DateTime.Now.AddSeconds(expiresInSeconds);
		options.HttpOnly = true;
		options.Secure = true;

		var os = context.UserSink;
		if (os is HttpSink hos)
		{
			(var response, var isFlushed, var error) = hos.GetResponse();
			if (response != null)
			{
				if (!response.HasStarted)
				{
					response.Cookies.Append(name, value, options);
				} else
				{
					var sink = context.GetSink("user");

					await sink.SendAsync(new ExecuteMessage("plang.writeCookie", new { name, value, expiresInSeconds }));
				}
				
			}
		}
		return null;
	}


	public async Task<IError?> DeleteCookie(string name)
	{


		HttpContext.Response.Cookies.Delete(name);
		return null;
	}

	public async Task<IError?> StreamFile(StreamMessage streamMessage, long startByte = 0, long? endByte = null)
	{
		var absolutePath = GetPath(streamMessage.FileName);
		if (!fileSystem.File.Exists(absolutePath))
		{
			return new NotFoundError("File not found");
		}

		var streamId = Guid.NewGuid().ToString();
		const int chunkSize = 64 * 1024; // 64KB chunks

		await using var stream = fileSystem.File.OpenRead(absolutePath);
		var fileLength = stream.Length;

		// Validate and adjust byte ranges
		if (startByte < 0 || startByte >= fileLength)
		{
			return new ProgramError($"Invalid start byte: {startByte}. File length is {fileLength}");
		}

		var actualEndByte = endByte.HasValue ? Math.Min(endByte.Value, fileLength - 1) : fileLength - 1;

		if (actualEndByte < startByte)
		{
			return new ProgramError($"End byte ({actualEndByte}) cannot be less than start byte ({startByte})");
		}

		// Seek to start position
		stream.Seek(startByte, SeekOrigin.Begin);

		var totalBytesToSend = actualEndByte - startByte + 1;
		var bytesSent = 0L;

		var sink = context.GetSink(streamMessage.Actor);
		var response = HttpContext.Response;

		// Send Start message with range info
		var meta = new Dictionary<string, object?>
		{
			["startByte"] = startByte,
			["endByte"] = actualEndByte,
			["totalBytes"] = fileLength,
			["rangeBytes"] = totalBytesToSend
		};

		await sink.SendAsync(new StreamMessage(
			StreamId: streamId,
			Phase: StreamPhase.Start,
			Actions: new[] { "stream" },
			ContentType: streamMessage.ContentType,
			FileName: streamMessage.FileName,
			Channel: streamMessage.Channel,
			Target: streamMessage.Target,
			Meta: meta
		));

		// Send file in chunks
		var buffer = new byte[chunkSize];
		int bytesRead;

		while (bytesSent < totalBytesToSend &&
			   (bytesRead = await stream.ReadAsync(buffer, 0,
				   (int)Math.Min(chunkSize, totalBytesToSend - bytesSent),
				   response.HttpContext.RequestAborted)) > 0)
		{
			await sink.SendAsync(new StreamMessage(
				StreamId: streamId,
				Phase: StreamPhase.Chunk,
				Bytes: new ReadOnlyMemory<byte>(buffer, 0, bytesRead),
				ContentType: streamMessage.ContentType,
				FileName: streamMessage.FileName,
				Channel: streamMessage.Channel
			));

			bytesSent += bytesRead;
		}

		// Send End message
		await sink.SendAsync(new StreamMessage(
			StreamId: streamId,
			Phase: StreamPhase.End,
			ContentType: streamMessage.ContentType,
			FileName: streamMessage.FileName,
			Channel: streamMessage.Channel
		));

		return null;
	}

	[Example("send 'file.pdf' to user", "path=file.pdf")]
	[Example(@"send 'document.docx', name=""custom file.docx""", @"path=document.docx, fileName=""custom file.docx""")]
	public async Task<IError?> SendFileToUser(string path, string? fileName = null, string? contentType = null, string actor = "user", string channel = "default")
	{
		var absolutePath = GetPath(path);

		if (!fileSystem.File.Exists(absolutePath))
		{
			return new NotFoundError("File not found");
		}

		string? mimeType = contentType;
		if (string.IsNullOrEmpty(contentType))
		{
			mimeType = RequestHandler.GetMimeType(path);
		}
		if (mimeType == null) mimeType = "application/octet-stream";

		if (string.IsNullOrEmpty(fileName))
		{
			var fileInfo = fileSystem.FileInfo.New(absolutePath);
			fileName = fileInfo.Name;
		}

		var response = HttpContext.Response;
		if (!response.HasStarted)
		{
			response.StatusCode = StatusCodes.Status200OK;
			response.ContentType = mimeType;

			var cd = new ContentDispositionHeaderValue("attachment");
			cd.SetHttpFileName(fileName);
			response.Headers[Microsoft.Net.Http.Headers.HeaderNames.ContentDisposition] = cd.ToString();

			await using var s = fileSystem.File.OpenRead(absolutePath);
			response.ContentLength = s.Length;
			await s.CopyToAsync(response.Body, response.HttpContext.RequestAborted);
			await response.Body.FlushAsync(response.HttpContext.RequestAborted);


			return null;
		}


		if (string.IsNullOrEmpty(fileName))
		{
			var fileInfo = fileSystem.FileInfo.New(absolutePath);
			fileName = fileInfo.Name;
		}

		var streamId = Guid.NewGuid().ToString();
		const int chunkSize = 64 * 1024; // 64KB chunks

		await using var stream = fileSystem.File.OpenRead(absolutePath);

		var sink = context.GetSink(actor);
		// Send Start message
		await sink.SendAsync(new StreamMessage(
			StreamId: streamId,
			Phase: StreamPhase.Start,
			ContentType: mimeType,
			FileName: fileName,
			Actions: new[] { "download" },
			Channel: channel

		));

		// Send file in chunks
		var buffer = new byte[chunkSize];
		int bytesRead;
		while ((bytesRead = await stream.ReadAsync(buffer, response.HttpContext.RequestAborted)) > 0)
		{
			await sink.SendAsync(new StreamMessage(
				StreamId: streamId,
				Phase: StreamPhase.Chunk,
				Bytes: new ReadOnlyMemory<byte>(buffer, 0, bytesRead),
				ContentType: mimeType,
				FileName: fileName,
				Channel: channel
			));
		}

		// Send End message
		await sink.SendAsync(new StreamMessage(
			StreamId: streamId,
			Phase: StreamPhase.End,
			ContentType: mimeType,
			FileName: fileName,
			Channel: channel
		));

		return null;
	}



	private async Task<IError?> ProcessWebsocketRequest(HttpListenerContext httpContext, IOutputSink outputStream)
	{
		return new Error("Not Supported");
		/*
		 * Not tested, so remove for now.
		 * 
		HttpListenerWebSocketContext webSocketContext = await httpContext.AcceptWebSocketAsync(subProtocol: null);
		WebSocket webSocket = webSocketContext.WebSocket;

		try
		{

			var outputStream = new WebsocketOutputStream(webSocket, signingService);
			var container = new ServiceContainer();
			container.RegisterForPLangWebserver(goal.AbsoluteAppStartupFolderPath, goal.RelativeGoalFolderPath, httpContext);

			var context = container.GetInstance<PLangAppContext>();
			context.Add(ReservedKeywords.IsHttpRequest, true);

			var engine = container.GetInstance<IEngine>();
			engine.Init(container);
			engine.HttpContext = httpContext;

			byte[] buffer = new byte[1024];

			while (webSocket.State == WebSocketState.Open)
			{
				var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

				if (result.MessageType == WebSocketMessageType.Close)
				{
					await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None);
				}
				else if (result.MessageType == WebSocketMessageType.Text)
				{
					string receivedMessage = System.Text.Encoding.UTF8.GetString(buffer, 0, result.Count);
				}
			}
			await engine.RunGoal(goal);

			await webSocket.ReceiveAsync(new ArraySegment<byte>(new byte[1024]), CancellationToken.None);
		}
		catch (Exception e)
		{
			logger.LogError(e.Message, e);
			Console.WriteLine("Exception: " + e.Message);
		}
		finally
		{
			if (webSocket != null)
				webSocket.Dispose();
		}
		*/
	}


	private List<WebSocketInfo> websocketInfos = new List<WebSocketInfo>();
	public record WebSocketInfo(ClientWebSocket ClientWebSocket, string Url, GoalToCallInfo GoalToCall, string WebSocketName, string ContentRecievedVariableName);
	public record WebSocketData(GoalToCallInfo GoalToCall, string Url, string Method, string Contract)
	{
		public Dictionary<string, object?> Parameters = new();
		public SignedMessage? Signature = null;
	};
	public async Task SendToWebSocket(object data, Dictionary<string, object?>? headers = null, string webSocketName = "default")
	{
		throw new NotImplementedException();
	}

	public async Task SendToWebSocket(GoalToCallInfo goalToCall, Dictionary<string, object?>? parameters = null, string webSocketName = "default")
	{
		var webSocketInfo = websocketInfos.FirstOrDefault(p => p.WebSocketName == webSocketName);
		if (webSocketInfo == null)
		{
			throw new RuntimeException($"Websocket with name '{webSocketName}' does not exists");
		}

		string url = webSocketInfo.Url;
		string method = "Websocket";
		string[] contracts = ["C0"];

		var obj = new WebSocketData(goalToCall, url, method, null);
		obj.Parameters = parameters;

		var signature = await programFactory.GetProgram<Modules.IdentityModule.Program>(goalStep).Sign(obj);
		obj.Signature = signature;

		byte[] message = System.Text.Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(obj));

		await webSocketInfo.ClientWebSocket.SendAsync(new ArraySegment<byte>(message), WebSocketMessageType.Text, true, CancellationToken.None);

	}
	public async Task<WebSocketInfo> StartWebSocketConnection(string url, GoalToCallInfo goalToCall, string webSocketName = "default", string contentRecievedVariableName = "%content%")
	{
		if (string.IsNullOrEmpty(url))
		{
			throw new RuntimeException($"url cannot be empty");
		}

		if (goalToCall != null)
		{
			throw new RuntimeException($"goalToCall cannot be empty");
		}

		if (!url.StartsWith("ws://") && !url.StartsWith("wss://"))
		{
			throw new RuntimeException($"url must start with ws:// or wss://. You url is '{url}'");
		}

		if (websocketInfos.FirstOrDefault(p => p.WebSocketName == webSocketName) != null)
		{
			throw new RuntimeException($"Websocket with name '{webSocketName}' already exists");
		}

		ClientWebSocket client = new ClientWebSocket();
		await client.ConnectAsync(new Uri(url), CancellationToken.None);
		var webSocketInfo = new WebSocketInfo(client, url, goalToCall, webSocketName, contentRecievedVariableName);

		websocketInfos.Add(webSocketInfo);

		Console.WriteLine("Connected to the server");

		_ = Task.Run(async () =>
		{
			byte[] buffer = new byte[1024];
			MemoryStream messageStream = new MemoryStream();
			while (true)
			{

				WebSocketReceiveResult result;
				do
				{
					result = await client.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
					await messageStream.WriteAsync(buffer, 0, result.Count);
				}
				while (!result.EndOfMessage);

				messageStream.Seek(0, SeekOrigin.Begin);

				if (result.MessageType == WebSocketMessageType.Close)
				{
					await client.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None);
					break;
				}
				else if (result.MessageType == WebSocketMessageType.Text)
				{
					StreamReader reader = new StreamReader(messageStream, Encoding.UTF8);
					string receivedMessage = await reader.ReadToEndAsync();
					reader.Dispose();

					var websocketData = JsonConvert.DeserializeObject<WebSocketData>(receivedMessage);
					if (websocketData == null || string.IsNullOrEmpty(websocketData.GoalToCall))
					{
						continue;
					}

					var signature = websocketData.Signature;
					var verifiedSignature = await programFactory.GetProgram<Modules.IdentityModule.Program>(goalStep).VerifySignature(signature);
					// todo: missing verifiedSignature.Error check
					if (verifiedSignature.Signature == null)
					{
						continue;
					}

					// A websocket message is from outside: the identity that signed it.
					using var origin = RunOrigin.External(verifiedSignature.Signature.Identity);
					await pseudoRuntime.RunGoal(engine, contextAccessor, fileSystem.RootDirectory, websocketData.GoalToCall);
				}
				messageStream.SetLength(0);
			}
			messageStream.Dispose();
		});

		return webSocketInfo;
	}



	private void AddToCallStack(IEngine engine, string goalName)
	{
		var goal = new Goal() { GoalName = goalName, RelativeGoalFolderPath = "No path" };
		var step = new GoalStep() { Name = "Step", RelativeGoalPath = goal.RelativeGoalPath, Goal = goal };
		goal.GoalSteps.Add(step);
		engine.Context.CallStack.EnterGoal(goal);
		engine.Context.CallStack.SetCurrentStep(goal.GoalSteps[0], 0);
	}

}


