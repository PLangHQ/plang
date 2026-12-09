using NBitcoin.Secp256k1;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Building.Model;
using PLang.Building.Parsers;
using PLang.Errors;
using PLang.Errors.AskUser;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.Services.OutputStream.Messages;
using PLang.Services.OutputStream.Sinks;
using PLang.Services.SigningService;
using PLang.Utils;
using Microsoft.Net.Http.Headers;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using UAParser;
using static PLang.Modules.WebserverModule.Program;
using static PLang.Runtime.Engine;
using static PLang.Utils.StepHelper;

namespace PLang.Modules.WebserverModule
{
	public class RequestHandler
	{
		private readonly Goal goal;
		private readonly GoalStep step;
		private readonly ILogger logger;
		private readonly IPLangFileSystem fileSystem;
		private readonly IdentityModule.Program identity;
		private readonly PrParser prParser;

		public RequestHandler(GoalStep step, ILogger logger, IPLangFileSystem fileSystem, Modules.IdentityModule.Program identity, PrParser prParser)
		{
			this.step = step;
			this.goal = step.Goal;
			this.logger = logger;
			this.fileSystem = fileSystem;
			this.identity = identity;
			this.prParser = prParser;
		}

		public async Task<(bool, string?, IError?)> HandleRequestAsync(IEngine requestEngine, PLangContext context, WebserverProperties webserverProperties)
		{
			IError? error = null;
			try
			{
				var httpContext = context.HttpContext!;
				var request = httpContext.Request;
				if (!request.Body.CanRead) return (false, null, null);

					if (HandleEmptyPath(httpContext)) return (false, null, null);

				if (webserverProperties.DefaultRequestProperties!.SignedRequestRequired && !request.Headers.TryGetValue("X-Signature", out var value))
				{
					return (false, null, new Error("All requests must be signed"));
				}


				(var signedMessage, error) = await VerifySignature(requestEngine, context);
				var routeDocs = false;
				if (error != null)
				{
					(var requestObjectValue2, var parseError) = await ParseRequest(context);

					// put "request" object into memory
					context.MemoryStack.Put(requestObjectValue2);
					return (false, signedMessage?.Identity, error);
				}


				if (IsRouteDocsRequest(request))
				{
					if (signedMessage == null)
					{
						httpContext.Response.StatusCode = 401;
					httpContext.Response.ContentType = "text/markdown; charset=utf-8";
					await httpContext.Response.WriteAsync(RouteDocs.ConnectInstructions($"{request.Scheme}://{request.Host}", request.Host.Host));
					return (false, null, new ErrorHandled(new UnauthorizedError("Route documentation requires a signed request (X-Signature).")));
					}

					routeDocs = true;

				}

				// this should be below
				(var requestObjectValue, error) = await ParseRequest(context);
				if (error != null) return (false, signedMessage?.Identity, error);

				// put "request" object into memory
				context.MemoryStack.Put(requestObjectValue);

				if (webserverProperties.OnRequestBegin != null)
				{
					error = await RunOnRequest(requestEngine, webserverProperties.OnRequestBegin, context);
					if (error != null) return (false, signedMessage?.Identity, error);
				}

				if (routeDocs)
				{
					error = await WriteRouteDocs(requestEngine, context, httpContext, request, webserverProperties);
					return (false, signedMessage?.Identity, error);
				}

				// The client's poll is the connection the server pushes on, with or without poll goals. Without them it went
				// to the route of the page as a plain request, and that route's render replaced the page the visitor was on.
				string? pollQuery = request.QueryString.Value;
				if (pollQuery?.StartsWith("?plang.poll=1") == true)
				{
					error = await HandlePlangPoll(requestEngine, context, webserverProperties, pollQuery);
					if (error != null) return (false, signedMessage?.Identity, error);

					//return true to create long lasting connection
					return (true, signedMessage?.Identity, null);
				}


				error = await HandleRequest(context, requestEngine, webserverProperties);
				if (error != null) return (false, signedMessage?.Identity, error);

				if (webserverProperties.OnRequestEnd != null)
				{
					error = await RunOnRequest(requestEngine, webserverProperties.OnRequestEnd, context);
					if (error != null) return (false, signedMessage?.Identity, error);
				}

				return (false, signedMessage?.Identity, error);

			}
			catch (Exception ex)
			{
				return (false, null, new ExceptionError(ex, ex.Message, goal, step));

			}

		}



		/// <summary>
		/// A request target without a path: `OPTIONS *` (asterisk-form) or `GET http://host HTTP/1.1` (absolute-form without a path).
		/// The first is answered here, 200 with Allow, the second is a request for "/" (RFC 9112 3.2.2). Anything else with an empty
		/// path is a bad request. One line is logged for each, as such a request never reaches the request log otherwise.
		/// Returns true when the response is complete.
		/// </summary>
		public static bool HandleEmptyPath(HttpContext httpContext)
		{
			var request = httpContext.Request;
			if (request.Path.HasValue) return false;

			var rawTarget = httpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpRequestFeature>()?.RawTarget;
			Console.WriteLine($"{DateTime.Now} - empty request path: {httpContext.Connection.RemoteIpAddress} | {request.Method} | {rawTarget} | {request.Headers.UserAgent}");

			if (rawTarget == "*")
			{
				if (!HttpMethods.IsOptions(request.Method))
				{
					httpContext.Response.StatusCode = 400;
					return true;
				}

				httpContext.Response.StatusCode = 200;
				httpContext.Response.Headers.Allow = "GET, HEAD, POST, PUT, PATCH, DELETE, OPTIONS";
				httpContext.Response.ContentLength = 0;
				return true;
			}

			request.Path = new PathString("/");
			return false;
		}

		private async Task<IError?> HandleRequest(PLangContext context, IEngine requestEngine, WebserverProperties webserverInfo)
		{
			try
			{
				Stopwatch stopwatch = Stopwatch.StartNew();
				IError? error = null;

				var httpContext = context.HttpContext!;
				var acceptedTypes = httpContext.Request.Headers.Accept.FirstOrDefault();

				var ip = httpContext.Connection.RemoteIpAddress?.ToString();
				var isPlangRequest = acceptedTypes?.StartsWith("application/plang") ?? false;
				if (isPlangRequest)
				{
					httpContext.Items["!metrics.kind"] = RequestMetrics.KindPlang;
					Console.WriteLine($"{DateTime.Now} - plang: {ip} | {httpContext.Request.Path} | {httpContext.Request.Headers.UserAgent}");

					error = await ProcessPlangRequest(context, webserverInfo, webserverInfo.Routings, requestEngine);
					return error;
				}

				(var goal, var routing, var slugVariables, error) = GetGoalByRouting(webserverInfo.Routings, httpContext.Request);
				if (error != null) return error;

				if (goal == null)
				{
					httpContext.Items["!metrics.kind"] = "general";
					return await ProcessGeneralRequest(httpContext);
				}
				httpContext.Items["!metrics.kind"] = RequestMetrics.KindGoal;
				httpContext.Items["!metrics.route"] = routing?.Path;

				if (routing == null)
				{
					return new NotFoundError($"Routing not found - {httpContext.Request.Path}({httpContext.Request.Method}) - {httpContext.Request.Headers.UserAgent}");
				}


				logger.LogInformation($" ---------- Request Starts ---------- - {stopwatch.ElapsedMilliseconds}");
				Console.WriteLine($"{DateTime.Now} - classic: {ip} | {httpContext.Request.Path} | {httpContext.Request.Headers.UserAgent}");
				error = await ProcessGoal(goal, slugVariables, webserverInfo, routing, context, requestEngine);

				logger.LogInformation($" ---------- Request Done ---------- - {stopwatch.ElapsedMilliseconds}");

				return error;
			}
			catch (Exception ex)
			{
				return new Error(ex.Message, Key: "WebserverCore", 500, ex);
			}
		}


		private string GetContentType(HttpRequest request)
		{
			string? contentType = request.Headers.Accept.FirstOrDefault();
			if (contentType?.StartsWith("application/plang") == true) return contentType;

			var ext = fileSystem.Path.GetExtension(request.Path);
			if (ext != null)
			{
				contentType = GetMimeType(ext);
				if (contentType != null) return contentType;
			}

			return "text/html";
		}




		private async Task<IError?> RunOnRequest(IEngine engine, GoalToCallInfo goalToCall, PLangContext context)
		{

			(_, var error) = await engine!.RunGoal(goalToCall, goal, context);
			if (error is IErrorHandled) error = null;
			return error;

		}

		private async Task<IError?> ProcessGoal(Goal goal, List<ObjectValue>? slugVariables, WebserverProperties webserverInfo,
			Routing routing, PLangContext context, IEngine requestEngine)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();

			var httpContext = context.HttpContext!;
			var resp = httpContext.Response;
			var request = httpContext.Request;

			IError? error;
			if (webserverInfo.OnGoalRequestBegin != null)
			{
				error = await RunOnRequest(requestEngine, webserverInfo.OnGoalRequestBegin, context);
				if (error != null) return error;
			}

			if (!resp.HasStarted && request.QueryString.Value == "__signature__")
			{
				resp.Headers.Add("X-Goal-Hash", goal.Hash);
				resp.Headers.Add("X-Goal-Signature", goal.Signature);
				resp.StatusCode = 200;
				return null;
			}

			long maxContentLength = routing.RequestProperties.MaxContentLengthInBytes ?? webserverInfo.DefaultRequestProperties?.MaxContentLengthInBytes ?? 1024 * 16;
			if (maxContentLength == 0) maxContentLength = webserverInfo.DefaultRequestProperties?.MaxContentLengthInBytes ?? 1024 * 16;
			if (request.ContentLength > maxContentLength)
			{
				return new Error($"Content sent to server is to big. Max {maxContentLength} bytes, got {request.ContentLength} - {request.Path} | {request.Method}", StatusCode: 413);
			}


			if (!resp.HasStarted)
			{
				string strEncoding = routing.ResponseProperties.ResponseEncoding;
				var encoding = Encoding.GetEncoding(strEncoding);

				resp.Headers["Content-Type"] = $"{routing.ResponseProperties.ContentType}; charset={encoding.BodyName}";
				if (context.UserSink is Services.OutputStream.Sinks.HttpSink httpSink) httpSink.UseRouteResponse(routing.ResponseProperties);

				resp.Headers.Add("X-Goal-Hash", goal.Hash);
				resp.Headers.Add("X-Goal-Signature", goal.Signature);
			}
			logger.LogTrace($"  - Starting parsing request - {stopwatch.ElapsedMilliseconds}");

			if (request.Method == "HEAD") return null;

			(var requestObjectValue, error) = await ParseRequest(context);
			if (error != null) return error;

			logger.LogTrace($"  - Done parsing request, doing callback info - {stopwatch.ElapsedMilliseconds}");

			(var callback, goal, error) = await GetCallbackInfos(request, goal);
			if (error != null) return error;
			if (goal == null) return new ProgramError("Server code has changed. New request needs to be made", step, StatusCode: 503);

			logger.LogTrace($"  - Done callback info, getting engine - {stopwatch.ElapsedMilliseconds}");

			if (requestObjectValue != null)
			{
				context.MemoryStack.Put(requestObjectValue, step);
			}
			context!.Callback = callback;
			if (slugVariables != null)
			{
				foreach (var item in slugVariables)
				{
					context.MemoryStack.Put(item, step, disableEvent: true);
				}
			}
			logger.LogDebug($"  - Run goal - {stopwatch.ElapsedMilliseconds}");

			(var vars, error) = await requestEngine.RunGoal(goal, context);
			//if (error is IErrorHandled) error = null;

			logger.LogDebug($"  - Return engine - {stopwatch.ElapsedMilliseconds}");

			if (error == null && webserverInfo.OnGoalRequestEnd != null)
			{
				error = await RunOnRequest(requestEngine, webserverInfo.OnGoalRequestEnd, context);
			}

			if (error == null && callback != null) await SendRenewedCallback(request, callback, context);

			return error;
		}

		// A form answer uses its callback's nonce, and a form that stays on the page ("email not found", drawn by the
		// callback goal) is sent again with the same callback: refused as used. The plang client gets the callback
		// signed again and swaps it into the form, so the next send is a new one. A second send of the same callback
		// (a double click) is still refused.
		private async Task SendRenewedCallback(HttpRequest request, Callback callback, PLangContext context)
		{
			if (!request.Headers.Accept.ToString().Contains("application/plang+json")) return;
			if (context.UserSink == null) return;

			var renewed = await CallbackHelper.Renew(identity, callback);
			await context.UserSink.SendAsync(new ExecuteMessage("plang.renewCallback", new { callback = renewed }));
		}

		private async Task<(Callback? Callback, Goal? goal, IError? Error)> GetCallbackInfos(HttpRequest request, Goal goal)
		{
			string? callbackValue = null;
			if (request.Headers.TryGetValue("X-Callback", out var headerValue))
			{
				callbackValue = headerValue.ToString();
			}
			if (string.IsNullOrEmpty(callbackValue) && request.HasFormContentType)
			{
				// A body we cannot read carries no callback. Reading it throws on a truncated or
				// malformed multipart body, which scanners send all day, and that became a 500.
				try
				{
					callbackValue = request.Form["callback"];
				}
				catch (Exception)
				{
					return (null, goal, null);
				}
				if (string.IsNullOrEmpty(callbackValue))
				{
					return (null, goal, null);
				}
			}

			if (string.IsNullOrEmpty(callbackValue)) return (null, goal, null);

			(var callback, var newCallback, var error) = await CallbackHelper.GetCallback(identity, callbackValue);
			if (newCallback != null) return (null, goal, new StatelessCallbackError(newCallback, message: error?.Message ?? "Callback error", statusCode: error?.StatusCode ?? 400));
			if (error != null) return (null, goal, error);

			var callbackInfo = callback.CallbackInfo;
			goal = prParser.GetAllGoals().FirstOrDefault(p => p.Hash == callbackInfo.GoalHash);

			return (callback, goal, null);
		}


		private async Task<IError?> ProcessPlangRequest(PLangContext context, WebserverProperties webserverInfo, List<Routing>? routings, IEngine requestEngine)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();

			var httpContext = context.HttpContext!;
			logger.LogDebug($" - Verify signature - {stopwatch.ElapsedMilliseconds}");
			if (!httpContext.Response.HasStarted)
			{
				httpContext.Response.ContentType = "application/plang+json; charset=utf-8";
			}

			logger.LogDebug($" - get routing - {stopwatch.ElapsedMilliseconds}");
			(var goal, var routing, var slugVariables, var error) = GetGoalByRouting(routings, httpContext.Request);

			if (error != null) return error;
			httpContext.Items["!metrics.route"] = routing?.Path;
			if (routing == null) return new NotFoundError($"Routing not found - {httpContext.Request.Path}({httpContext.Request.Method}) - {httpContext.Request.Headers.UserAgent}");
			if (goal == null) return new NotFoundError($"Goal not found - {httpContext.Request.Path}({httpContext.Request.Method}) - {httpContext.Request.Headers.UserAgent}");

			var rp = routing.ResponseProperties with { ContentType = "application/plang+json" };
			routing = routing with { ResponseProperties = rp };

			logger.LogDebug($" - ProcessGoal starts - {stopwatch.ElapsedMilliseconds}");

			error = await ProcessGoal(goal, slugVariables, webserverInfo, routing, context, requestEngine);

			logger.LogDebug($" - ProcessGoal done - {stopwatch.ElapsedMilliseconds}");
			return error;
		}


		/// <summary>
		/// A signature names the request it was made for: plang's http client signs "url" (the path and query) and "method".
		/// A signature replayed on another url or with another method is refused, so a route that checks %Identity% needs no
		/// guard of its own. A signature without them (the browser client signs neither yet) is not bound here.
		/// </summary>
		private static IError? CheckSignedRequest(SignedMessage? signature, HttpRequest request)
		{
			if (signature?.Headers == null) return null;

			var signedMethod = SignedHeader(signature, "method");
			if (signedMethod != null && !signedMethod.Equals(request.Method, StringComparison.OrdinalIgnoreCase))
			{
				return new UnauthorizedError($"The signature was made for method {signedMethod}, this request is {request.Method}. Sign the request again.");
			}

			var signedUrl = SignedHeader(signature, "url");
			if (signedUrl != null)
			{
				string signedPath = Uri.UnescapeDataString(signedUrl);
				string fullPath = Uri.UnescapeDataString((request.PathBase + request.Path).ToString() + request.QueryString);
				if (!signedPath.Equals(fullPath, StringComparison.Ordinal))
				{
					return new UnauthorizedError($"The signature was made for {signedUrl}, this request is {fullPath}. Sign the request again.");
				}
			}
			return null;
		}

		private static string? SignedHeader(SignedMessage signature, string name)
		{
			var header = signature.Headers!.FirstOrDefault(p => p.Key.Equals(name, StringComparison.OrdinalIgnoreCase));
			return header.Key == null ? null : header.Value?.ToString();
		}

		/// <summary>
		/// X-Signature-Error tells the client why its signature was refused when signing again gets past it:
		/// "expired" (made too long ago, or on a clock that is wrong; the Date header has the server's time) or
		/// "nonce" (already used). The body is the app's own error page, so the client cannot rely on reading it.
		/// </summary>
		private static void SetSignatureErrorHeader(HttpContext httpContext, IError error)
		{
			if (httpContext.Response.HasStarted) return;

			var message = error.Message ?? "";
			string? reason = null;
			if (message.StartsWith(PLangSigningService.ExpiredMessage) || message.StartsWith(PLangSigningService.TooOldMessage)) reason = "expired";
			else if (message.StartsWith(PLangSigningService.NonceUsedMessage)) reason = "nonce";

			if (reason != null) httpContext.Response.Headers["X-Signature-Error"] = reason;
		}

		private async Task<(SignedMessage? SignedMessage, IError? Error)> VerifySignature(IEngine engine, PLangContext context)
		{
			if (context.SignedMessage != null) return (context.SignedMessage, null);

			var httpContext = context.HttpContext!;

			if (!httpContext.Request.Headers.TryGetValue("X-Signature", out var signatureHeader))
			{
				return (null, null);
			}

			var signatureData = signatureHeader.ToString();
			if (string.IsNullOrEmpty(signatureData))
			{
				return (null, new UnauthorizedError("X-Signature is empty. Use plang app or compatible to continue."));
			}

			var request = httpContext.Request;
			var headers = new Dictionary<string, object?>();
			foreach (var header in httpContext.Request.Headers)
			{
				headers[header.Key] = header.Value;
			}

			byte[]? rawBody = await GetRawBody(request);
			if (rawBody == null) return (null, new Error("Cannot read body"));

			// The url and method are checked before the signature is verified, so a signature replayed on another request
			// is refused without its nonce being spent, and the request it was made for still goes through.
			SignedMessage? claimed = null;
			try { claimed = JsonConvert.DeserializeObject<SignedMessage>(signatureData); } catch (Newtonsoft.Json.JsonException) { }
			var boundError = CheckSignedRequest(claimed, request);
			if (boundError != null) return (null, boundError);

			// A signature without the hash of the body would let anyone who captured it send any body with it.
			if (rawBody.Length > 0 && claimed != null && claimed.Data == null)
			{
				return (null, new Error("The signature does not cover the body of the request. Sign the request with the hash of its body.",
					"InvalidSignatureData", StatusCode: 400));
			}

			var verifiedSignatureResult = await identity.VerifySignature(signatureData, headers, rawBody);
			if (verifiedSignatureResult.Error != null)
			{
				SetSignatureErrorHeader(httpContext, verifiedSignatureResult.Error);
				return (null, verifiedSignatureResult.Error);
			}

			boundError = CheckSignedRequest(verifiedSignatureResult.Signature, request);
			if (boundError != null) return (null, boundError);

			if (verifiedSignatureResult.Signature != null)
			{
				context.SignedMessage = verifiedSignatureResult.Signature;
				context.Identity = verifiedSignatureResult.Signature.Identity;

				context.MemoryStack.Put(new DynamicObjectValue("Identity", () =>
				{
					return context.Identity;
				}));
				context.MemoryStack.Put(new DynamicObjectValue("!Signature", () =>
				{
					return context.SignedMessage;
				}));
			}

			return verifiedSignatureResult;
		}

		// The documentation of a path is shown only to someone who is allowed to run what is under it: the
		// before goal events of the goals on that path run first (an app's login and role checks are such
		// events), and when one of them redirects or fails, that answer is the answer.
		private async Task<IError?> WriteRouteDocs(IEngine requestEngine, PLangContext context, HttpContext httpContext, HttpRequest request, WebserverProperties webserverProperties)
		{
			// The same thing ProcessGoal does before a goal runs. An app loads the logged in user there,
			// and its checks need that user.
			if (webserverProperties.OnGoalRequestBegin != null)
			{
				var beginError = await RunOnRequest(requestEngine, webserverProperties.OnGoalRequestBegin, context);
				if (beginError != null) return beginError;
			}

			var docs = new RouteDocs(
				routing => GetGoalBuildDirPath(routing, request).Item1,
				subGoalPath => prParser.GetGoal(fileSystem.Path.Join(fileSystem.RootDirectory, subGoalPath).AdjustPathToOs()),
				goal => ReadGoalDescription(goal),
				goal => new GoalEffects(
					prPath => prParser.GetGoal(fileSystem.Path.Join(fileSystem.RootDirectory, prPath).AdjustPathToOs()),
					(fileName, goalFolder) => ReadSqlFile(fileName, goalFolder),
					(caller, name) => GoalHelper.GetGoal(caller.RelativeGoalPath, caller.AbsoluteAppStartupFolderPath,
						new GoalToCallInfo(name), prParser.GetGoals(), prParser.GetSystemGoals()).Item1).Analyze(goal));

			var path = request.Path.Value ?? "/";
			var decisions = new Dictionary<string, bool>();
			foreach (var goalToCheck in docs.GoalsToAuthorize(webserverProperties.Routings, path))
			{
				var (_, eventError) = await requestEngine.GetEventRuntime().RunGoalEvents(PLang.Events.EventType.Before, goalToCheck);
				if (httpContext.Response.HasStarted) return null;

				var denied = eventError != null || httpContext.Response.StatusCode is >= 300 and < 400;
				decisions[goalToCheck.RelativeGoalFolderPath] = !denied;
				if (denied)
				{
					httpContext.Response.StatusCode = 200;
					httpContext.Response.Headers.Remove("Location");
				}
			}

			var markdown = docs.Build(webserverProperties.Routings, path,
				goal => decisions.TryGetValue(goal.RelativeGoalFolderPath, out var allowed) && allowed);
			if (markdown == null)
			{
				var baseUrl = $"{request.Scheme}://{request.Host}";
				var forbidden = new Error($"You may not run any of the routes under this path. Your key ({context.Identity}) is either not registered to a user or that user has no access here. " +
					$"Ask an administrator to register this public key for you. {baseUrl}/? explains how a key is made and registered.", Key: "Forbidden", StatusCode: 403);
				httpContext.Response.StatusCode = 403;
				httpContext.Response.ContentType = "text/markdown; charset=utf-8";
				await httpContext.Response.WriteAsync(forbidden.Message);
				return new ErrorHandled(forbidden);
			}

			httpContext.Response.StatusCode = 200;
			httpContext.Response.ContentType = "text/markdown; charset=utf-8";
			await httpContext.Response.WriteAsync(markdown);
			return null;
		}

		private string? ReadSqlFile(string fileName, string goalFolder)
		{
			var inGoalFolder = fileSystem.Path.Join(goalFolder, fileName).AdjustPathToOs();
			if (fileSystem.File.Exists(inGoalFolder)) return fileSystem.File.ReadAllText(inGoalFolder);

			var inRoot = fileSystem.Path.Join(fileSystem.RootDirectory, fileName).AdjustPathToOs();
			return fileSystem.File.Exists(inRoot) ? fileSystem.File.ReadAllText(inRoot) : null;
		}

		private string? ReadGoalDescription(Goal goal)
		{
			// PrParser drops Description from the loaded goal to save memory, so it is read from the .pr file here.
			// Only used for the route documentation, never on a normal request.
			if (string.IsNullOrEmpty(goal.AbsolutePrFilePath) || !fileSystem.File.Exists(goal.AbsolutePrFilePath)) return null;
			var pr = JObject.Parse(fileSystem.File.ReadAllText(goal.AbsolutePrFilePath));
			return pr["Description"]?.ToString();
		}

		private static bool IsRouteDocsRequest(HttpRequest request)
		{
			if (request.Method != "GET") return false;
			var rawTarget = request.HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpRequestFeature>()?.RawTarget;
			return rawTarget != null && rawTarget.EndsWith("?") && !rawTarget.Contains("?plang");
		}

		private async Task<byte[]?> GetRawBody(HttpRequest request)
		{
			request.EnableBuffering();
			if (!request.Body.CanRead) return null;

			using var ms = new MemoryStream();
			await request.Body.CopyToAsync(ms);
			request.Body.Position = 0;
			return ms.ToArray();
		}

		private async Task<IError?> HandlePlangPoll(IEngine requestEngine, PLangContext context, WebserverProperties props, string query)
		{
			var httpContext = context.HttpContext!;
			SignedMessage? signedMessage = context.SignedMessage;
			if (signedMessage == null) return null;

			var outputStream = context.UserSink as HttpSink;
			if (outputStream == null) return new Error("OutputStream is not HttpOutputStream");

			LiveConnection? liveResponse = null;
			outputStream.LiveConnections.TryGetValue(context.Identity, out liveResponse);

			bool startPoll = requestEngine.LiveConnections.ContainsKey(context.Identity);

			var response = httpContext.Response;
			if (!response.HasStarted)
			{
				response.ContentType = "application/plang+json; charset=utf-8";
				response.Headers.Add("Cache-Control", "no-cache");
			}

			if (liveResponse != null)
			{
				liveResponse.IsFlushed = true;
				outputStream.LiveConnections.AddOrReplace(signedMessage.Identity, liveResponse);
			}
			else
			{
				outputStream.LiveConnections.AddOrReplace(signedMessage.Identity, new LiveConnection(httpContext.Response, true));
			}

			if (props.OnPollRefresh != null && query.StartsWith("?plang.poll=1&refresh=1"))
			{
				var (_, error) = await requestEngine.RunGoal(props.OnPollRefresh, goal, context);
				return error;
			}
			else if (props.OnPollStart != null)
			{
				var (_, error) = await requestEngine.RunGoal(props.OnPollStart, goal, context);
				return error;
			}

			return null;
		}



		/// <summary>
		/// Does the client already hold this exact version of the file?
		/// </summary>
		/// <remarks>
		/// If-None-Match wins outright when present, per RFC 9110: it is an exact comparison,
		/// where If-Modified-Since is only a timestamp and cannot see two edits in one second.
		/// Both are checked because a browser sends whichever validator it was given.
		/// </remarks>
		private static bool IsNotModified(HttpRequest request, string etag, DateTimeOffset lastModified)
		{
			var ifNoneMatch = request.Headers[HeaderNames.IfNoneMatch].ToString();
			if (!string.IsNullOrEmpty(ifNoneMatch))
			{
				// A client may send several, and "*" means any representation.
				foreach (var candidate in ifNoneMatch.Split(','))
				{
					var value = candidate.Trim();
					if (value == "*" || value == etag) return true;
				}
				return false;
			}

			var ifModifiedSince = request.Headers[HeaderNames.IfModifiedSince].ToString();
			if (!string.IsNullOrEmpty(ifModifiedSince)
				&& DateTimeOffset.TryParse(ifModifiedSince, CultureInfo.InvariantCulture,
					DateTimeStyles.AdjustToUniversal, out var since))
			{
				return lastModified <= since;
			}

			return false;
		}

		/// <summary>
		/// Reads a single byte range off the request, so a browser can seek in a video and
		/// Safari on iOS can play one at all (it refuses a video unless the server answers
		/// Range with 206).
		/// </summary>
		/// <remarks>
		/// Returns false when the whole file should be sent instead, which RFC 9110 allows
		/// for anything the server does not want to handle: no header, a unit other than
		/// bytes, several ranges, a malformed spec, or an If-Range that no longer matches.
		/// The ETag is weak, and If-Range only matches a strong one, so only the date form
		/// of If-Range can match here.
		/// </remarks>
		private static bool TryGetRange(HttpRequest request, DateTimeOffset lastModified, long length, out long start, out long end, out bool unsatisfiable)
		{
			start = 0;
			end = length - 1;
			unsatisfiable = false;

			var header = request.Headers[HeaderNames.Range].ToString();
			if (string.IsNullOrEmpty(header) || !header.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase)) return false;

			var ifRange = request.Headers[HeaderNames.IfRange].ToString();
			if (!string.IsNullOrEmpty(ifRange))
			{
				if (!DateTimeOffset.TryParse(ifRange, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var ifRangeDate)
					|| ifRangeDate != lastModified) return false;
			}

			var spec = header.Substring("bytes=".Length).Trim();
			if (spec.Contains(',')) return false;

			var dash = spec.IndexOf('-');
			if (dash < 0) return false;
			var first = spec.Substring(0, dash).Trim();
			var last = spec.Substring(dash + 1).Trim();

			if (first.Length == 0)
			{
				if (!long.TryParse(last, NumberStyles.None, CultureInfo.InvariantCulture, out var suffix)) return false;
				if (suffix == 0 || length == 0)
				{
					unsatisfiable = true;
					return true;
				}
				start = Math.Max(0, length - suffix);
				end = length - 1;
				return true;
			}

			if (!long.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out start)) return false;
			if (last.Length == 0)
			{
				end = length - 1;
			}
			else if (!long.TryParse(last, NumberStyles.None, CultureInfo.InvariantCulture, out end) || end < start)
			{
				return false;
			}

			if (start >= length)
			{
				unsatisfiable = true;
				return true;
			}
			if (end >= length) end = length - 1;
			return true;
		}

		private static async Task CopyBytesAsync(Stream source, Stream destination, long count)
		{
			var buffer = new byte[81920];
			while (count > 0)
			{
				var read = await source.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, count)));
				if (read == 0) break;
				await destination.WriteAsync(buffer.AsMemory(0, read));
				count -= read;
			}
		}

		/// <summary>Removes one `vN` path segment, or null if there is none.</summary>
		private static string? StripVersionSegment(string path)
		{
			var sep = System.IO.Path.DirectorySeparatorChar;
			var parts = path.Split(sep, '/');
			for (int i = 0; i < parts.Length - 1; i++)
			{
				var p = parts[i];
				if (p.Length < 2 || (p[0] != 'v' && p[0] != 'V')) continue;
				if (!p.Skip(1).All(char.IsLetterOrDigit)) continue;
				if (!p.Skip(1).Any(char.IsDigit)) continue;
				return string.Join(sep, parts.Where((_, j) => j != i));
			}
			return null;
		}

		/// <summary>The Key of the error for a request whose path is no route and no file type that is served.</summary>
		public const string NoRouteNoFileKey = "NoRouteNoFile";

		private async Task<IError?> ProcessGeneralRequest(HttpContext httpContext)
		{
			var requestedFile = httpContext.Request.Path.Value;
			if (string.IsNullOrEmpty(requestedFile)) return new NotFoundError($"Path is empty - {httpContext.Request.Path}({httpContext.Request.Method}) - {httpContext.Request.Headers.UserAgent}");

			requestedFile = requestedFile.AdjustPathToOs();

			// .db, .data, .build and .git sit inside the app folder, and a .json, .txt or .png in them was
			// served to anyone who knew the path: chats, drafts, screenshots and the machine snapshot of the
			// server watcher. Any dot segment is closed, .well-known is the one the web itself asks for.
			if (requestedFile.Split('/', '\\').Any(s => s.StartsWith('.') && s != ".well-known"))
			{
				httpContext.Response.StatusCode = 404;
				await httpContext.Response.CompleteAsync();
				return null;
			}

			var filePath = fileSystem.Path.Join(fileSystem.GoalsPath!, requestedFile);
			var fileExtension = fileSystem.Path.GetExtension(filePath);
			var mimeType = GetMimeType(fileExtension);
			if (mimeType == null)
			{
				// A path that is no route and no file type that is served (/api/todos, /nonexistent) is not found: 404. It is an error
				// that goes to the error events of the app with its own Key, so an app tells "no route, no file" (scanner hits) from a
				// 404 that a goal throws on purpose.
				httpContext.Response.StatusCode = 404;
				return new Error($"No route and no file - {httpContext.Request.Path.ToString()} | {httpContext.Request.Method} - {httpContext.Request.Headers.UserAgent}", NoRouteNoFileKey, StatusCode: 404);
			}

			// /js/app/v7/main.js -> /js/app/main.js. A version segment in the PATH (not the query)
			// is inherited by relative imports, so one bump breaks every cached module together.
			if (!fileSystem.File.Exists(filePath))
			{
				var unversioned = StripVersionSegment(requestedFile);
				if (unversioned != null)
				{
					var candidate = fileSystem.Path.Join(fileSystem.GoalsPath!, unversioned);
					if (fileSystem.File.Exists(candidate)) filePath = candidate;
				}
			}

			if (!fileSystem.File.Exists(filePath))
			{
				// Complete it, or the caller's "no error means 200" turns this into an empty 200.
				httpContext.Response.StatusCode = 404;
				await httpContext.Response.CompleteAsync();
				return null;
			}

			// Static files went out with no Last-Modified, no ETag and no Cache-Control, so a
			// browser had nothing to validate against and fell back to its own heuristic. Each
			// file then aged independently, which is how a page ends up running a fresh module
			// against a stale one it imports. Seen in production on rafbokin.is: a new Plang.js
			// calling storeTier() on a cached ECDSASigner.js that predated the method.
			//
			// "no-cache" does not mean do not cache, it means cache but revalidate. With a
			// validator present the repeat cost is a 304 with no body, so this is cheaper than
			// today for unchanged files and, unlike today, never serves a stale mix.
			var fileInfo = fileSystem.FileInfo.New(filePath);
			var lastModified = new DateTimeOffset(fileInfo.LastWriteTimeUtc).ToUniversalTime();
			// Truncate to whole seconds: HTTP dates have no sub-second precision, so comparing
			// an untruncated timestamp against the header the browser echoes back never matches
			// and every request would be a miss.
			lastModified = lastModified.AddTicks(-(lastModified.Ticks % TimeSpan.TicksPerSecond));
			var etag = $"W/\"{lastModified.ToUnixTimeSeconds():x}-{fileInfo.Length:x}\"";

			if (!httpContext.Response.HasStarted)
			{
				httpContext.Response.Headers[HeaderNames.ETag] = etag;
				httpContext.Response.Headers[HeaderNames.LastModified] = lastModified.ToString("R");
				httpContext.Response.Headers[HeaderNames.CacheControl] = "no-cache";
				httpContext.Response.Headers[HeaderNames.AcceptRanges] = "bytes";
			}

			if (IsNotModified(httpContext.Request, etag, lastModified))
			{
				// A 304 must not carry a body, and must not claim a length it will not send.
				httpContext.Response.StatusCode = StatusCodes.Status304NotModified;
				httpContext.Response.Headers.Remove(HeaderNames.ContentLength);
				// Complete it here. The caller sets 200 on any response that has not started
				// yet, and a bodyless reply never starts on its own, so without this the 304
				// is silently rewritten to 200 and the file is sent after all.
				await httpContext.Response.CompleteAsync();
				return null;
			}

			try
			{
				await using var stream = fileSystem.File.OpenRead(filePath);

				if (!httpContext.Response.HasStarted && TryGetRange(httpContext.Request, lastModified, stream.Length, out var rangeStart, out var rangeEnd, out var unsatisfiable))
				{
					if (unsatisfiable)
					{
						httpContext.Response.StatusCode = StatusCodes.Status416RangeNotSatisfiable;
						httpContext.Response.Headers[HeaderNames.ContentRange] = $"bytes */{stream.Length}";
						httpContext.Response.Headers.Remove(HeaderNames.ContentLength);
						await httpContext.Response.CompleteAsync();
						return null;
					}

					var count = rangeEnd - rangeStart + 1;
					httpContext.Response.StatusCode = StatusCodes.Status206PartialContent;
					httpContext.Response.Headers[HeaderNames.ContentRange] = $"bytes {rangeStart}-{rangeEnd}/{stream.Length}";
					httpContext.Response.ContentLength = count;
					httpContext.Response.ContentType = mimeType;
					stream.Seek(rangeStart, SeekOrigin.Begin);
					await CopyBytesAsync(stream, httpContext.Response.Body, count);
					return null;
				}

				if (httpContext.Response.HasStarted)
				{
					int i = 0;
				}
				else
				{
					httpContext.Response.ContentLength = stream.Length;
					httpContext.Response.ContentType = mimeType;
				}
				await stream.CopyToAsync(httpContext.Response.Body);

			}
			catch (Exception ex)
			{
				Console.WriteLine($"     - {filePath} - end read stream - {httpContext.TraceIdentifier} | ex:" + ex);
			}
			return null;
		}
		public static string? GetMimeType(string extension)
		{
			switch (extension)
			{
				case ".txt": return "text/plain";
				case ".html": return "text/html";
				case ".css": return "text/css";

				case ".jpg": case ".jpeg": return "image/jpeg";
				case ".png": return "image/png";
				case ".gif": return "image/gif";
				case ".svg": return "image/svg+xml";
				case ".webp": return "image/webp";
				case ".ico": return "image/x-icon";

				case ".woff": return "font/woff";
				case ".woff2": return "font/woff2";
				case ".ttf": return "application/font-ttf";

				case ".js": return "application/javascript";
				case ".json": return "application/json";
				case ".map": return "application/json";
				case ".xml": return "application/xml";
				case ".csv": return "application/csv";

				case ".mp4": return "video/mp4";
				case ".webm": return "video/webm";

				case ".pdf": return "application/pdf";


				default: return null;
			}
		}

		private (Goal?, Routing?, List<ObjectValue>? SlugVariables, IError?) GetGoalByRouting(List<Routing>? routings, HttpRequest request)
		{
			// Not request.Path == null: for a PathString that is true for an empty path too (a request such as
			// `OPTIONS *` or `GET http://host`), which is not an error of the server: no route matches it, 404.
			if (request == null || routings == null)
			{
				return (null, null, null, new ProgramError("request object empty", step, StatusCode: 500));
			}

			foreach (var routing in routings)
			{
				(var isMatch, var variables, var error) = TryMatch(routing, request);
				if (error != null) return (null, null, null, error);
				if (isMatch)
				{
					(var goal, error) = GetGoalBuildDirPath(routing, request);
					return (goal, routing, variables, error);
				}

			}

			return (null, null, null, null);
		}

		private (Goal?, IError?) GetGoalBuildDirPath(Routing routing, HttpRequest request)
		{
			if (string.IsNullOrEmpty(routing.Route?.Goal?.Name)) return (null, new ProgramError("Goal name in route is empty", step, StatusCode: 500));

			var result = GoalHelper.GetGoal("/", fileSystem.RootDirectory, routing.Route.Goal, prParser.GetGoals(), new List<Goal>());
			if (result.Item1 != null) return (result.Item1, null);

			var goal = prParser.GetGoalByAppAndGoalName(fileSystem.RelativeAppPath, routing.Route.Goal.Name);
			if (goal != null)
			{
				return (goal, null);
			}

			var goalName = request.Path.Value?.AdjustPathToOs();
			if (goalName == null) return (null, new ProgramError("Goal name could not be extracted from request path", step, StatusCode: 500));

			if (goalName.StartsWith(fileSystem.Path.DirectorySeparatorChar))
			{
				goalName = goalName.Substring(1);
			}
			goalName = goalName.RemoveExtension();
			string goalBuildDirPath = fileSystem.Path.Join(fileSystem.BuildPath, goalName).AdjustPathToOs();
			if (fileSystem.Directory.Exists(goalBuildDirPath))
			{
				return (prParser.GetGoal(fileSystem.Path.Join(goalBuildDirPath, ISettings.GoalFileName)), null);
			}

			logger.LogDebug($"Path doesnt exists - goalBuildDirPath:{goalBuildDirPath}");
			return (null, null);

		}

		string[] supportedHeaders = ["p-target", "p-actions"];

		private void ParseHeaders(PLangContext context, IOutputSink outputStream)
		{
			var httpContext = context.HttpContext;
			var headers = httpContext.Request.Headers;

			context.UiOutputProperties = new UiOutputProperties(httpContext.Request.Path.ToString());

			var target = headers.FirstOrDefault(p => p.Key.Equals("p-target", StringComparison.OrdinalIgnoreCase));
			if (!string.IsNullOrEmpty(target.Value.FirstOrDefault()))
			{
				context.UiOutputProperties.Target = target.Value.FirstOrDefault();
			}
			var errorTarget = headers.FirstOrDefault(p => p.Key.Equals("p-error-target", StringComparison.OrdinalIgnoreCase));
			if (!string.IsNullOrEmpty(errorTarget.Value.FirstOrDefault()))
			{
				context.UiOutputProperties.ErrorTarget = errorTarget.Value.FirstOrDefault();
			}
			var actions = headers.FirstOrDefault(p => p.Key.Equals("p-actions", StringComparison.OrdinalIgnoreCase));
			if (!string.IsNullOrEmpty(actions.Value.FirstOrDefault()))
			{
				context.UiOutputProperties.Actions = new();
				foreach (var item in actions.Value)
				{
					if (item == null) continue;
					context.UiOutputProperties.Actions.Add(item);
				}
			}
		}

		private async Task<(ObjectValue? ObjectValue, IError? Error)> ParseRequest(PLangContext context)
		{
			HttpContext httpContext = context.HttpContext!;
			if (httpContext is null) return (null, new Error("context is empty"));
			if (httpContext.Items.TryGetValue("request", out object? value) && value != null)
			{
				return (value as ObjectValue, null);
			}
			;

			Stopwatch stopwatch = Stopwatch.StartNew();
			var parameters = new Dictionary<string, object?>();
			var req = httpContext.Request;

			ObjectValue objectValue;
			logger.LogDebug($"    - ParseHeader - {stopwatch.ElapsedMilliseconds}");
			ParseHeaders(context, context.UserSink);
			logger.LogDebug($"    - GetRequest - {stopwatch.ElapsedMilliseconds}");
			var rawBody = await ReadBodyText(req);
			var properties = GetRequestProperties(httpContext, rawBody);
			logger.LogDebug($"    - Done with GetRequest - {stopwatch.ElapsedMilliseconds}");
			// ---------- JSON --------------------------------------------------------
			if (req.HasJsonContentType())
			{
				logger.LogDebug($"    - JsonHandler starts - {stopwatch.ElapsedMilliseconds}");

				var bodyString = rawBody;

				if (!string.IsNullOrEmpty(bodyString))
				{
					// A client that sends an application/json content type but a body that is not json is
					// a bad request, not a server fault. Scanners do it all day long, and an unhandled
					// parse exception here turned each one into a 500 that woke the error mail.
					try
					{
						// Parse into JToken (can be JObject or JArray)
						JToken json = JToken.Parse(bodyString);
						parameters.Add("body", json);
					}
					catch (Newtonsoft.Json.JsonReaderException ex)
					{
						return (null, new Error($"Body is not valid json - {httpContext.Request.Path} | {httpContext.Request.Method} - {ex.Message}", StatusCode: 400));
					}
				}

				logger.LogDebug($" - JsonHandler done - {stopwatch.ElapsedMilliseconds}");
			}

			// ---------- Form / Multipart (fields + files) ---------------------------
			if (req.HasFormContentType)
			{
				logger.LogDebug($"    - FormHandler starts - {stopwatch.ElapsedMilliseconds}");

				if (!parameters.ContainsKey("body"))
				{
					try
					{
						var form = await req.ReadFormAsync();
						// IFormCollection is case insensitive, so `From` and `from` (Mailgun posts both, same value)
						// arrive as one field with two identical values. Identical repeats collapse to one value;
						// different repeats (checkboxes) stay an array.
						var fields = form.ToDictionary(
							pair => pair.Key,
							pair => pair.Value.Count > 1 && pair.Value.Distinct().Count() > 1
									 ? (object)pair.Value.ToArray()          // keep all repeated values
									 : (object)pair.Value.First()!           // single value
						);

						var payload = new Dictionary<string, object?>(fields, StringComparer.OrdinalIgnoreCase);
						if (form.Files.Count > 0)
						{
							payload.Add("_files", form.Files);
						}

						if (payload.Count > 0)
						{
							parameters.Add("body", payload);
						}
					}
					catch (Exception ex)
					{
						var ip = httpContext.Connection.RemoteIpAddress?.ToString();

						Console.WriteLine($"{DateTime.Now} - ERRPR:{ip} | {httpContext.Request.Path} | {httpContext.Request.Headers.UserAgent}\nmultipart error:{ex}");
					}
				}

				logger.LogDebug($"    - FormHandler done - {stopwatch.ElapsedMilliseconds}");

			}

			if (req.Query.Count > 0)
			{
				var query = req.Query.ToDictionary(k => k.Key, k => (object?)k.Value.ToString());
				if (query.Count > 0)
				{
					var qs = new Dictionary<string, object?>();
					foreach (var (k, v) in query)
					{
						qs.Add(k, v);
					}
					parameters.Add("query", query);
				}
			}

			objectValue = new ObjectValue("request", parameters, properties: properties);
			httpContext.Items.Add("request", objectValue);
			logger.LogDebug($"    - Return request object - {stopwatch.ElapsedMilliseconds}");
			return (objectValue, null);
		}

		private object? GetJsonElementValue(JsonElement e) => e.ValueKind switch
		{
			JsonValueKind.String => e.GetString(),
			JsonValueKind.Number => e.TryGetInt64(out var i) ? i : e.GetDouble(),
			JsonValueKind.True
		  or JsonValueKind.False => e.GetBoolean(),
			JsonValueKind.Null => null,
			_ => e.GetRawText()        // array/object ⇒ JSON string
		};



		private static bool HasCallback(HttpRequest request)
		{
			if (request.Headers.ContainsKey("X-Callback")) return true;
			if (!request.HasFormContentType) return false;

			// request.Form reads the body, and a truncated or malformed multipart body throws here.
			// Routing then died with a 500 although nothing was wrong on our side: a body we cannot
			// read carries no callback, which is all this question asks.
			try
			{
				return !string.IsNullOrEmpty(request.Form["callback"]);
			}
			catch (Exception)
			{
				return false;
			}
		}

		private (bool, List<ObjectValue>?, IError?) TryMatch(Routing routing, HttpRequest request)
		{

			var path = request.Path.Value;
			if (path == null) return (false, null, null);

			var route = routing.Route;
			if (route == null) return (false, null, null);

			var m = route.PathRegex.Match(path);
			if (!m.Success)
			{
				foreach (var paramInfo in routing.Route.ParamInfos ?? new List<ParamInfo>())
				{
					if (paramInfo.DefaultValue != null && !string.IsNullOrEmpty(paramInfo.DefaultValue.ToString()))
					{
						path += $"/{paramInfo.DefaultValue.ToString()}";
					}
				}
				m = route.PathRegex.Match(path);
				if (!m.Success)
				{
					return (false, null, null);
				}
			}

			var methods = routing.RequestProperties.Methods ?? ["GET"];

			//todo: just temp, should be in build
			// A request carrying a callback is resuming a goal that an `ask user` on this very route
			// paused. The form posts back to the url it was rendered from, and that url is often a GET
			// only route. The callback is signed by the server, so it is proof this exact continuation
			// is allowed, and the route's declared methods do not apply to it. Without this, every
			// route that renders a form has to be declared [get, post] or the submit 404s, which is a
			// trap that bites repeatedly.
			if (request.Method != "HEAD" && !HasCallback(request))
			{
				var method = methods.FirstOrDefault(p => p.Equals(request.Method, StringComparison.OrdinalIgnoreCase));
				if (method == null) return (false, null, null);
			}

			var dict = m.Groups.Keys
							 .Where(k => k != "0")
							 .ToDictionary(k => k, k => m.Groups[k].Value,
										   StringComparer.OrdinalIgnoreCase);

			// query placeholders
			if (route.QueryMap is { } qmap)
			{
				foreach (var (queryKey, varName) in qmap)
				{
					var value = request.Query[queryKey].ToString();
					if (string.IsNullOrEmpty(value)) return (false, null, new ProgramError($"Missing {queryKey} from url")); // required query missing
					dict[varName] = value;
				}
			}

			List<ObjectValue> variables = new();
			foreach (var item in dict)
			{
				var name = item.Key.Replace("__dot__", ".");
				var paramInfo = route.ParamInfos?.FirstOrDefault(p => p.Name.Trim('%').Equals(name, StringComparison.OrdinalIgnoreCase));
				// `/product/%id%(number)`: the type is checked, so /product/abc does not run the goal with %id% "abc".
				// A value that is not of the type is no match for this route (another route may match, else 404).
				var (ok, value) = TypedRouteValue(item.Value, paramInfo);
				if (!ok) return (false, null, null);
				variables.Add(new ObjectValue(name, value));
			}

			return (true, variables, null);
		}

		private static (bool Ok, object? Value) TypedRouteValue(string value, ParamInfo? paramInfo)
		{
			if (paramInfo == null) return (true, value);
			if (!string.IsNullOrEmpty(paramInfo.RegexValidation))
			{
				try
				{
					if (!System.Text.RegularExpressions.Regex.IsMatch(value, paramInfo.RegexValidation)) return (false, null);
				}
				catch (ArgumentException) { }
			}
			var type = paramInfo.Type?.Trim().ToLowerInvariant();
			switch (type)
			{
				case null or "" or "string" or "text":
					return (true, value);
				case "number" or "int" or "integer" or "long" or "int64" or "int32":
					return long.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var l) ? (true, l) : (false, null);
				case "decimal" or "double" or "float":
					return decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var d) ? (true, d) : (false, null);
				case "bool" or "boolean":
					return bool.TryParse(value, out var b) ? (true, b) : (false, null);
				case "guid":
					return Guid.TryParse(value, out var g) ? (true, g) : (false, null);
				default:
					return (true, value);
			}
		}


		/// <summary>
		/// The body as UTF-8 text exactly as it came, for %request!RawBody% (a webhook's HMAC is computed over these bytes,
		/// not over the parsed body). The stream is buffered and rewound, so the form reader still reads it. A multipart
		/// body carries files and is not kept as text.
		/// </summary>
		private static async Task<string?> ReadBodyText(HttpRequest request)
		{
			if (request.ContentType?.StartsWith("multipart/", StringComparison.OrdinalIgnoreCase) == true) return null;

			request.EnableBuffering();
			if (!request.Body.CanRead) return null;

			using var reader = new StreamReader(request.Body, new System.Text.UTF8Encoding(false), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
			var text = await reader.ReadToEndAsync();
			request.Body.Position = 0;
			return text;
		}

		private Properties? GetRequestProperties(HttpContext httpContext, string? rawBody)
		{
			var request = httpContext.Request;
			Properties properties = new();
			properties.Add(new ObjectValue("Method", request.Method));
			properties.Add(new ObjectValue("RawBody", rawBody));
			properties.Add(new ObjectValue("Path", request.Path.Value));
			properties.Add(new ObjectValue("QueryString", request.QueryString.ToString()));
			properties.Add(new ObjectValue("HasFormContentType", request.HasFormContentType));
			properties.Add(new ObjectValue("HasJsonContentType", request.HasJsonContentType()));

			properties.Add(new ObjectValue("ContentLength", request.ContentLength));
			properties.Add(new ObjectValue("ContentType", request.ContentType));
			// A snapshot, not the live IHeaderDictionary. Everything on the memory stack has to
			// outlive the request, because a "dont wait" goal reads it after the response is gone.
			properties.Add(new ObjectValue("Headers", request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString())));
			properties.Add(new ObjectValue("KeepAlive", request.Headers.KeepAlive.ToString()));

			request.Headers.TryGetValue("X-Requested-With", out var ajax);
			properties.Add(new ObjectValue("IsAjax", ajax.ToString().Equals("XMLHttpRequest", StringComparison.OrdinalIgnoreCase)));
			properties.Add(new ObjectValue("Ip", httpContext.Connection.RemoteIpAddress?.ToString()));

			if (!string.IsNullOrEmpty(request.Headers.UserAgent))
			{
				properties.Add(new ObjectValue("UserAgent", request.Headers.UserAgent.ToString()));
				var clientInfo = ParseUserAgent(request.Headers.UserAgent.ToString());

				properties.Add(new ObjectValue("ClientInfo", clientInfo));
			}

			// Each header is a property too (%request!Accept-Language%), but never in place of a property plang sets itself:
			// a client that sends a header named Ip, IsAjax or Method must not change %request!Ip%, %request!IsAjax% or %request!Method%.
			var ownNames = new HashSet<string>(properties.Select(p => p.Name), StringComparer.OrdinalIgnoreCase) { "UserAgent", "ClientInfo" };
			foreach (var item in request.Headers)
			{
				if (ownNames.Contains(item.Key)) continue;
				properties.Add(new ObjectValue(item.Key, item.Value.ToString()));
			}

			return properties;
		}

		// uap-core's catch all spider rule is anchored to the first 100 characters of the user
		// agent: "^.{0,100}(bot|BUbiNG|...)". Crawlers that disguise themselves as a browser push
		// their marker past that limit and are read as an ordinary visitor. Applebot is the one
		// that matters to us, it sits at character 119 behind "Version/17.4 Safari/605.1.15", so
		// Device.Family came back as "Mac" and IsSpider as false. Remove the Safari token by hand
		// and the same ruleset detects it, which is how the limit was found.
		//
		// These rules are prepended to the embedded ruleset, so upstream is untouched and the
		// package can be updated without losing them. Unanchored on purpose: that is the whole
		// point, the marker is allowed to sit anywhere in the string.
		static readonly string[] extraSpiderRegexes = new[]
		{
			"(Applebot|AppleNewsBot)",
			"(GPTBot|OAI-SearchBot|ChatGPT-User|ClaudeBot|Claude-Web|anthropic-ai|PerplexityBot|Bytespider|Amazonbot|meta-externalagent)",
			"(HeadlessChrome)",
		};

		static Parser parser = BuildParser();

		static Parser BuildParser()
		{
			// A user agent parser that throws takes every request with it, so a failure here has
			// to fall back rather than propagate. The embedded ruleset is what GetDefault uses.
			try
			{
				using var stream = typeof(Parser).Assembly.GetManifestResourceStream("UAParser.regexes.json");
				if (stream == null) return Parser.GetDefault();

				using var reader = new StreamReader(stream);
				var root = System.Text.Json.Nodes.JsonNode.Parse(reader.ReadToEnd())?.AsObject();
				var devices = root?["device_parsers"]?.AsArray();
				if (root == null || devices == null) return Parser.GetDefault();

				for (int i = extraSpiderRegexes.Length - 1; i >= 0; i--)
				{
					devices.Insert(0, new System.Text.Json.Nodes.JsonObject
					{
						["regex"] = extraSpiderRegexes[i],
						["regex_flag"] = "i",
						["device_replacement"] = "Spider",
						["brand_replacement"] = "Spider",
						["model_replacement"] = "Desktop",
					});
				}

				return Parser.FromJson(root.ToJsonString(), null);
			}
			catch
			{
				return Parser.GetDefault();
			}
		}

		// Parser.FromJson has no overload that takes an IMemoryCache, only GetDefault does, so
		// Parse must be called with useCache false or it dereferences a null cache and throws on
		// every request. Parsing runs 633 device rules, so it is worth caching, and this keeps
		// that without depending on the library's own cache.
		static readonly System.Collections.Concurrent.ConcurrentDictionary<string, UAParser.Objects.ClientInfo> uaCache = new();
		internal static int UserAgentCacheCount => uaCache.Count;

		static UAParser.Objects.ClientInfo ParseUserAgent(string userAgent)
		{
			if (uaCache.TryGetValue(userAgent, out var cached)) return cached;

			var info = parser.Parse(userAgent, false);
			// Bounded so a stream of junk user agents cannot grow it without limit.
			if (uaCache.Count < 5000) uaCache.TryAdd(userAgent, info);
			return info;
		}

	}
}
