using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OpenAI.Chat;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.Services.LlmService;
using PLang.Utils.Extractors;
using System.Globalization;
using System.Text;

namespace PLang.Services.OpenAi
{
	public class OpenAiService : ILlmService
	{
		private readonly ISettings settings;
		private readonly ILogger logger;
		private readonly LlmCaching llmCaching;
		private readonly PLangAppContext context;

		protected string appId = "7d3112c4-d4a1-462b-bf83-417bb4f02994";
		protected string url = "https://api.openai.com/v1/chat/completions";
		protected string settingKey = "OpenAiKey";


		public IContentExtractor Extractor { get; set; }

		public OpenAiService(ISettings settings, ILogger logger, LlmCaching llmCaching, PLangAppContext context)
		{
			this.logger = logger;
			this.llmCaching = llmCaching;
			this.context = context;
			this.settings = settings;

			this.Extractor = new JsonExtractor();
			if (this.GetType() != typeof(OpenAiService) && appId == "7d3112c4-d4a1-462b-bf83-417bb4f02994")
			{
				appId = "";
			}
		}


		// gpt-5.x and the o-series take a different request shape. Checked against the api rather
		// than assumed - LlmRequest defaults temperature, top_p and the penalties to 0, and of those:
		//   max_tokens          -> rejected, wants max_completion_tokens
		//   temperature 0       -> rejected, "only the default (1) value is supported"
		//   top_p 0             -> rejected
		//   penalties 0         -> accepted
		// so temperature and top_p are left out entirely and the model uses its own defaults.
		// PLangLlmService already switched the token parameter for o-models; this is the same rule
		// for the openai service, extended to gpt-5. gpt-4o accepts max_completion_tokens as well,
		// so nothing in use today changes shape unnecessarily.
		// Every generation after gpt-5 keeps the new shape, so the test is on the generation number
		// rather than a list of names: gpt-6.1-sol was sent the old shape and the api rejected it.
		protected static bool UsesCompletionTokenSchema(string? model)
		{
			if (string.IsNullOrEmpty(model)) return false;

			if (model.StartsWith("o", StringComparison.OrdinalIgnoreCase)) return true;
			if (!model.StartsWith("gpt-", StringComparison.OrdinalIgnoreCase)) return false;

			var generation = model.Substring(4).Split('.', '-')[0];
			return int.TryParse(generation, out var number) && number >= 5;
		}

		// The model actually called. A subclass that talks to one fixed model returns it here so the
		// llm cache can tell the services apart: the cache key includes question.model, and without
		// this every service shared one key and a build could be served an answer from a different
		// model than the one it asked for.
		protected virtual string ModelName(LlmRequest question) => question.model;

		// Overridable so subclasses (e.g. PoolsideService) can change model/params without duplicating Query.
		protected virtual string BuildRequestBody(LlmRequest question)
		{
			if (UsesCompletionTokenSchema(question.model))
			{
				return $@"{{
		""model"":""{question.model}"",
		""max_completion_tokens"":{question.maxLength},
		""frequency_penalty"":{question.frequencyPenalty.ToString(CultureInfo.InvariantCulture)},
		""presence_penalty"":{question.presencePenalty.ToString(CultureInfo.InvariantCulture)},
		""messages"":{JsonConvert.SerializeObject(question.promptMessage)}
			}}";
			}

			return $@"{{
		""model"":""{question.model}"",
		""temperature"":{question.temperature.ToString(CultureInfo.InvariantCulture)},
		""max_tokens"":{question.maxLength},
		""top_p"":{question.top_p.ToString(CultureInfo.InvariantCulture)},
		""frequency_penalty"":{question.frequencyPenalty.ToString(CultureInfo.InvariantCulture)},
		""presence_penalty"":{question.presencePenalty.ToString(CultureInfo.InvariantCulture)},
		""messages"":{JsonConvert.SerializeObject(question.promptMessage)}
			}}";
		}

		// What can be said about a failed call without the body to say it with.
		private static string DescribeFailure(HttpResponseMessage response, string? responseBody, string? model)
		{
			if (!string.IsNullOrWhiteSpace(responseBody)) return responseBody;

			model ??= "unknown";
			var reason = (int)response.StatusCode switch
			{
				401 or 403 => "the key was refused, check %Settings.OpenAiKey%",
				404 => $"the model {model} was not found on this account",
				413 => "the request was too large",
				429 => "the account is rate limited or out of credit",
				>= 500 => "the service is having trouble, it is worth retrying",
				_ => "no reason was given"
			};
			return $"OpenAI returned {(int)response.StatusCode} with an empty body for model {model}: {reason}";
		}

		private string? GetBearer()
		{
			// App settings first, then the shared store, read directly: the old way switched the
			// settings repository to the shared store and back, process wide state that parallel goal
			// builds interleaved, so the key was found or missed depending on timing. Only when both
			// miss is the user asked, and the answer lands in the app settings.
			// The key is %Settings.OpenAiKey% (InceptionKey, PoolsideKey), the app's or else the machine's.
			// A key saved by an older runtime is in the service's own line, read after it.
			var bearer = settings.GetOrDefault<string>(typeof(SettingsService.Settings), settingKey, "");
			if (string.IsNullOrEmpty(bearer))
			{
				bearer = settings.GetOrDefault<string>(this.GetType(), settingKey, "");
			}
			if (string.IsNullOrEmpty(bearer) && !string.IsNullOrEmpty(appId))
			{
				bearer = settings.GetShared<string>(appId, this.GetType(), settingKey);
			}
			if (string.IsNullOrEmpty(bearer))
			{
				bearer = settings.Get(typeof(SettingsService.Settings), settingKey, "", $"Type in API key for LLM service ({settingKey} was not found in this app's settings or the shared settings)");
			}
			return bearer;
		}

		// Tools with reasoning are only available on /v1/responses; chat completions refuses any
		// reasoning_effort but none when function tools are present. The history is kept in the
		// Responses item shape (message, function_call, function_call_output, reasoning) so a
		// reasoning item can be sent back on the next turn and the model keeps its thread.
		public virtual async Task<(LlmChatResult? Result, IError? Error)> Chat(LlmChatRequest request)
		{
			var body = new Dictionary<string, object?>();
			body["model"] = request.Model ?? "gpt-5.4-mini";
			body["input"] = request.Messages;
			if (!string.IsNullOrEmpty(request.Reasoning))
			{
				body["reasoning"] = new Dictionary<string, object?> { ["effort"] = request.Reasoning };
			}
			if (request.Tools != null && request.Tools.Count > 0)
			{
				body["tools"] = request.Tools.Select(t => new Dictionary<string, object?>
				{
					["type"] = "function",
					["name"] = t.Name,
					["description"] = t.Description,
					["parameters"] = t.Parameters
				}).ToList();
			}
			if (request.TextFormat != null)
			{
				body["text"] = new Dictionary<string, object?> { ["format"] = request.TextFormat };
			}

			using var httpClient = new HttpClient();
			httpClient.Timeout = TimeSpan.FromSeconds(request.TimeoutInSeconds);
			using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/responses");
			httpRequest.Headers.UserAgent.ParseAdd("plang v0.1");
			httpRequest.Headers.Add("Authorization", $"Bearer {GetBearer()}");
			// a sensitive value (a setting, one marked sensitive) never goes to the llm
			httpRequest.Content = new StringContent(PLang.Utils.SensitiveValues.Redact(JsonConvert.SerializeObject(body)) ?? "", Encoding.UTF8, "application/json");

			string responseBody;
			try
			{
				using var response = await httpClient.SendAsync(httpRequest);
				responseBody = await response.Content.ReadAsStringAsync();
				if (!response.IsSuccessStatusCode)
				{
					// The body is the message when there is one. When there is not, and a 4xx with an
					// empty body does happen, passing it through produced an error that said nothing at
					// all: a build died on ServiceError(400) with a blank reason and no way to tell
					// whether it was the key, the model, the size of the request or the service itself.
					return (null, new ServiceError(DescribeFailure(response, responseBody, request.Model), this.GetType(), StatusCode: (int)response.StatusCode));
				}
			}
			catch (Exception ex)
			{
				return (null, new ServiceError(ex.Message, this.GetType(), Exception: ex));
			}

			var json = Newtonsoft.Json.Linq.JObject.Parse(responseBody);
			var items = new List<object>();
			var toolCalls = new List<LlmToolCall>();
			string? text = null;
			foreach (var item in json["output"] as Newtonsoft.Json.Linq.JArray ?? new Newtonsoft.Json.Linq.JArray())
			{
				items.Add(item);
				var type = item["type"]?.ToString();
				if (type == "function_call")
				{
					toolCalls.Add(new LlmToolCall(item["call_id"]?.ToString() ?? "", item["name"]?.ToString() ?? "", item["arguments"]?.ToString() ?? "{}"));
				}
				else if (type == "message")
				{
					var parts = item["content"] as Newtonsoft.Json.Linq.JArray;
					if (parts != null)
					{
						// A turn can hold more than one message item, and a trailing one is often empty.
						// Assigning here would let that empty item wipe the answer, so text accumulates.
						var partText = string.Join("", parts.Where(p => p["type"]?.ToString() == "output_text").Select(p => p["text"]?.ToString()));
						if (!string.IsNullOrEmpty(partText))
						{
							text = string.IsNullOrEmpty(text) ? partText : text + "\n" + partText;
						}
					}
				}
			}
			var usage = new LlmUsage(json["usage"]?["input_tokens"]?.ToObject<long>() ?? 0, json["usage"]?["output_tokens"]?.ToObject<long>() ?? 0, json["usage"]?["input_tokens_details"]?["cached_tokens"]?.ToObject<long>() ?? 0);
			UsageCounter.Llm(llmCaching.RootDirectory, body["model"]?.ToString(), usage.InputTokens, usage.CachedTokens, usage.OutputTokens);
			return (new LlmChatResult(items, text, toolCalls, usage), null);
		}

		public virtual async Task<(T? Response, IError? Error)> Query<T>(LlmRequest question) where T : class
		{
			var result = await Query(question, typeof(T));
			return ((T?)result.Item1, result.Item2);
		}
		public virtual async Task<(object? Response, IError? Error)> Query(LlmRequest question, Type responseType)
		{
			return await Query(question, responseType, 0);
		}
		public virtual async Task<(object? Response, IError? Error)> Query(LlmRequest question, Type responseType, int errorCount)
		{
			var extractor = ExtractorFactory.GetExtractor(question, responseType);
			Extractor = extractor;
			question.model = ModelName(question);

			var q = llmCaching.GetCachedQuestion(appId, question);
			if (!question.Reload && question.caching && q != null && q.RawResponse != null)
			{
				try
				{
					question.RawResponse = q.RawResponse;
					return (extractor.Extract(q.RawResponse, responseType, null), null);

				}
				catch { }
			}

			var httpClient = new HttpClient();
			var httpMethod = new HttpMethod("POST");
			var request = new HttpRequestMessage(httpMethod, string.IsNullOrWhiteSpace(question.Url) ? url : question.Url);
			string? bearer = string.IsNullOrEmpty(question.ApiKey) ? GetBearer() : question.ApiKey;

			// a sensitive value (a setting, one marked sensitive) never goes to the llm
			string data = PLang.Utils.SensitiveValues.Redact(BuildRequestBody(question)) ?? "";
			request.Headers.UserAgent.ParseAdd("plang v0.1");
			request.Headers.Add("Authorization", $"Bearer {bearer}");
			request.Content = new StringContent(data, Encoding.GetEncoding("UTF-8"), "application/json");
			// A request the service holds without answering is given up after 3 minutes and asked again (below). It used
			// to wait 5 minutes and then was taken for an answer that could not be read, three more times: a build sat
			// up to 20 minutes on one step, at 0% cpu, and looked hung.
			httpClient.Timeout = TimeSpan.FromMinutes(3);
			try
			{

				using (var response = await httpClient.SendAsync(request))
				{

					string responseBody = await response.Content.ReadAsStringAsync();
					if (!response.IsSuccessStatusCode)
					{
						return (null, new ServiceError(DescribeFailure(response, responseBody, question.model), this.GetType(), StatusCode: (int)response.StatusCode));
					}

					var json = JsonConvert.DeserializeObject<dynamic>(responseBody);
					if (json == null || json.choices == null || json.choices.Count == 0)
					{
						return (null, new ServiceError("Could not parse Llm response: " + responseBody, this.GetType(),
							HelpfulLinks: "This error should not happen under normal circumstances, please report the issue https://github.com/PLangHQ/plang/issues"
							));
					}

					question.RawResponse = json.choices[0].message.content.ToString();
					if (json.usage != null)
					{
						long promptTokens = json.usage.prompt_tokens != null ? (long)json.usage.prompt_tokens : 0;
						long completionTokens = json.usage.completion_tokens != null ? (long)json.usage.completion_tokens : 0;
						long cachedTokens = json.usage.prompt_tokens_details?.cached_tokens != null ? (long)json.usage.prompt_tokens_details.cached_tokens : 0;
						question.Usage = new LlmUsage(promptTokens, completionTokens, cachedTokens);
					}
					UsageCounter.Llm(llmCaching.RootDirectory, question.model, question.Usage?.InputTokens ?? 0, question.Usage?.CachedTokens ?? 0, question.Usage?.OutputTokens ?? 0);

					var obj = extractor.Extract(question.RawResponse, responseType, question.Tools);
					if (question.caching)
					{
						llmCaching.SetCachedQuestion(appId, question);
					}
					var ov = new ObjectValue("data", obj);

					return (obj, null);
				}
			}
			catch (Exception ex) when (ex is TaskCanceledException || ex is HttpRequestException)
			{
				// No answer came (timed out, connection dropped): the same question again, twice at most.
				if (errorCount < 2)
				{
					logger?.LogWarning($"LLM request got no answer ({ex.GetType().Name}: {ex.Message}), asking again");
					return await Query(question, responseType, ++errorCount);
				}
				return (null, new ServiceError($"The LLM service gave no answer after {errorCount + 1} tries: {ex.Message}", this.GetType(), Exception: ex, StatusCode: 504));
			}
			catch (Exception ex)
			{
				if (errorCount < 3)
				{
					string assitant = $@"
### error in your response ###
I could not deserialize your response. This is the error. Please try to fix it.
{ex.ToString()}
### error in your response ###
";
					question.promptMessage.Add(new LlmMessage("system", assitant));

					var qu = new LlmRequest(question.type, question.promptMessage, question.model, question.caching);
					return await Query(qu, responseType, ++errorCount);
				}
				return (null, new ServiceError(ex.Message, this.GetType(), Exception: ex));

			} finally
			{
				request.Dispose();
				httpClient.Dispose();
			}
		}


	}
}
