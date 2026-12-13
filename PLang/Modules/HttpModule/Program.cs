using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Asn1.Cmp;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Errors.Types;
using PLang.Interfaces;
using PLang.Models;
using PLang.Models.Formats;
using PLang.Modules.WebCrawlerModule.Models;
using PLang.Runtime;
using PLang.Utils;
using System.ComponentModel;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using static System.Net.WebRequestMethods;

namespace PLang.Modules.HttpModule
{
	[Description("Make Http request. Mare sure to format Bearer authentication correctly in headers variable")]
	[PLang.Attributes.Effect(PLang.Attributes.Effects.None)]
	public class Program(IPLangFileSystem fileSystem, IHttpClientFactory httpClientFactory,
		Modules.ProgramFactory programFactory, VariableHelper variableHelper) : BaseProgram()
	{
		private new readonly IPLangFileSystem fileSystem = fileSystem;
		private new readonly VariableHelper variableHelper = variableHelper;

		public record HttpRequest(string Url, string Method = "GET", object? Data = null, Dictionary<string, object?>? Headers = null, string Encoding = "utf-8", string ContentType = "text/html", int TimeoutInSeconds = 30, bool SignRequest = true);


		[PLang.Attributes.Effect(PLang.Attributes.Effects.WritesFiles)]
		public async Task<(string Path, IError? Error, Properties? Properties)> DownloadFile(string url, string pathToSaveTo,
			bool overwriteFile = false,
			Dictionary<string, object>? headers = null, bool createPathToSaveTo = true, bool doNotDownloadIfFileExists = false)
		{

			var absoluteSaveTo = GetPath(pathToSaveTo);
			if (doNotDownloadIfFileExists && fileSystem.File.Exists(absoluteSaveTo))
			{
				return (absoluteSaveTo, null, null);
			}


			using (var client = httpClientFactory.CreateClient())
			{
				if (headers != null)
				{
					foreach (var header in headers)
					{
						var value = header.Value;
						if (value != null)
						{
							client.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, value.ToString());
						}
					}
				}
				client.DefaultRequestHeaders.UserAgent.ParseAdd("plang v0.1");

				Dictionary<string, object?> requestValue = new();
				requestValue.Add("Headers", client.DefaultRequestHeaders);
				requestValue.Add("Url", url);
				Properties properties = new();
				var requestPropertyOv = new Runtime.ObjectValue("Request", requestValue);
				properties.Add(requestPropertyOv);

				using (HttpResponseMessage response = await client.GetAsync(url))
				{
					response.EnsureSuccessStatusCode();

					if (fileSystem.File.Exists(absoluteSaveTo))
					{
						if (overwriteFile)
						{
							fileSystem.File.Delete(absoluteSaveTo);
						}
						else
						{
							var responseObj = GetHttpResponse(properties, response);
							return (absoluteSaveTo, new ProgramError($"File already exists at that location", goalStep, function), responseObj);
						}
					}
					if (createPathToSaveTo)
					{
						string? dirPath = Path.GetDirectoryName(absoluteSaveTo);
						if (dirPath != null && !fileSystem.Directory.Exists(dirPath))
						{
							fileSystem.Directory.CreateDirectory(dirPath);
						}
					}

					await using (Stream contentStream = await response.Content.ReadAsStreamAsync(),
								 fileStream = fileSystem.FileStream.New(absoluteSaveTo, FileMode.Create, FileAccess.Write, FileShare.None))
					{
						await contentStream.CopyToAsync(fileStream);
					}

					var resObj = GetHttpResponse(properties, response);
					return (absoluteSaveTo, null, resObj);
				}
			}
		}

		[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
		public async Task<(object? Data, IError? Error, Properties Properties)> Request(HttpRequest request)
		{
			return await Request(request.Url, request.Method, request.Data, !request.SignRequest, request.Headers, request.Encoding, request.ContentType, request.TimeoutInSeconds);
		}
		[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
		public async Task<(object? Data, IError? Error, Properties Properties)> Post(string url, object? data = null, bool doNotSignRequest = false, Dictionary<string, object>? headers = null, string encoding = "utf-8", string contentType = "application/json", int timeoutInSeconds = 30)
		{
			return await Request(url, "POST", data, doNotSignRequest, headers, encoding, contentType, timeoutInSeconds);
		}
		[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
		public async Task<(object? Data, IError? Error, Properties Properties)> Patch(string url, object? data = null, bool doNotSignRequest = false, Dictionary<string, object>? headers = null, string encoding = "utf-8", string contentType = "application/json", int timeoutInSeconds = 30)
		{
			return await Request(url, "PATCH", data, doNotSignRequest, headers, encoding, contentType, timeoutInSeconds);
		}
		public async Task<(object? Data, IError? Error, Properties Properties)> Get(string url, object? data = null, bool doNotSignRequest = false, Dictionary<string, object>? headers = null, string encoding = "utf-8", string contentType = "application/json", int timeoutInSeconds = 30)
		{
			return await Request(url, "GET", data, doNotSignRequest, headers, encoding, contentType, timeoutInSeconds);
		}
		public async Task<(object? Data, IError? Error, Properties Properties)> Option(string url, object? data = null, bool doNotSignRequest = false, Dictionary<string, object>? headers = null, string encoding = "utf-8", string contentType = "application/json", int timeoutInSeconds = 30)
		{
			return await Request(url, "OPTION", data, doNotSignRequest, headers, encoding, contentType, timeoutInSeconds);
		}
		public async Task<(object? Data, IError? Error, Properties Properties)> Head(string url, object? data = null, bool doNotSignRequest = false, Dictionary<string, object>? headers = null, string encoding = "utf-8", string contentType = "application/json", int timeoutInSeconds = 30)
		{
			return await Request(url, "HEAD", data, doNotSignRequest, headers, encoding, contentType, timeoutInSeconds);
		}
		[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
		public async Task<(object? Data, IError? Error, Properties Properties)> Put(string url, object? data = null, bool doNotSignRequest = false, Dictionary<string, object>? headers = null, string encoding = "utf-8", string contentType = "application/json", int timeoutInSeconds = 30)
		{
			return await Request(url, "PUT", data, doNotSignRequest, headers, encoding, contentType, timeoutInSeconds);
		}
		[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
		public async Task<(object? Data, IError? Error, Properties Properties)> Delete(string url, object? data = null, bool doNotSignRequest = false, Dictionary<string, object>? headers = null, string encoding = "utf-8", string contentType = "application/json", int timeoutInSeconds = 30)
		{
			return await Request(url, "DELETE", data, doNotSignRequest, headers, encoding, contentType, timeoutInSeconds);
		}

		[Description("Send binary file to server. Make sure to set correct headers on correct header variable, requestHeaders or contentHeader")]
		[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
		public async Task<(object? Data, IError? Error, Properties Properties)> SendBinaryOfFile(string url, string filePath, string httpMethod = "POST",
			Dictionary<string, object>? requestHeaders = null, Dictionary<string, object>? contentHeaders = null,
			string encoding = "utf-8", int timeoutInSeconds = 30)
		{
			// url and the headers are filled when they are loaded from the step; what a variable holds is sent as it is.
			var requestUrl = url;
			if (requestUrl == null)
			{
				return (null, new ProgramError("url cannot be empty", goalStep, function), null);
			}


			using (var httpClient = httpClientFactory.CreateClient())
			using (var fileStream = fileSystem.File.OpenRead(filePath))
			{
				using (var request = new HttpRequestMessage(new HttpMethod(httpMethod), requestUrl.ToString()))
				{


					if (requestHeaders != null)
					{
						foreach (var header in requestHeaders)
						{
							request.Headers.TryAddWithoutValidation(header.Key, header.Value?.ToString());
						}
					}
					request.Headers.UserAgent.ParseAdd("plang v0.1");
					var content = new StreamContent(fileStream);

					content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
					if (contentHeaders != null)
					{
						foreach (var header in contentHeaders)
						{
							content.Headers.TryAddWithoutValidation(header.Key, header.Value?.ToString());
						}
					}
					Dictionary<string, object?> requestValue = new();
					requestValue.Add("Headers", content.Headers);
					requestValue.Add("Url", url);
					Properties properties = new();
					var requestPropertyOv = new Runtime.ObjectValue("Request", requestValue);
					properties.Add(requestPropertyOv);

					request.Content = content;
					using (var response = await httpClient.SendAsync(request))
					{

						if (response.IsSuccessStatusCode)
						{

							string responseBody = await response.Content.ReadAsStringAsync();
							var responseObj = GetHttpResponse(properties, response);
							return (responseBody, null, responseObj);
						}
						else
						{

							var errorDetails = await response.Content.ReadAsStringAsync();
							var responseObj = GetHttpResponse(properties, response);
							return (null, new ProgramError(errorDetails, goalStep, function), responseObj);
						}
					}
				}
			}
		}

		[Description("Post a FileStream to url. When a value is written in the step with an @ sign first, it defines that it should be a FileStream; a value that a variable holds never makes the app read a file on the disk; it is an attachment only when what follows the @ is the content in base64 (`@<base64>;type=text/calendar;name=x.ics`). data may contain something like file=@%fileName%;type=%fileType%, then keep as one value for the file parameter. The function will parse the file and type")]
		[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
		public async Task<(object? Data, IError? Error, Properties? Properties)> PostMultipartFormData(string url, object data, string httpMethod = "POST",
			bool doNotSignRequest = false, Dictionary<string, object>? headers = null,
			string encoding = "utf-8", int timeoutInSeconds = 30)
		{
			using (var httpClient = httpClientFactory.CreateClient())
			{
				httpClient.Timeout = new TimeSpan(0, 0, timeoutInSeconds);

				var requestUrl = url;
				if (requestUrl == null)
				{
					return (null, new ProgramError("url cannot be empty", goalStep, function), null);
				}

				using (var request = new HttpRequestMessage(new HttpMethod(httpMethod), requestUrl.ToString()))
				{

					using (var content = new MultipartFormDataContent())
					{
						List<Stream> fileStreams = new();
						var properties = JObject.Parse(data.ToString()).Properties();
						var written = WrittenMultipartData();
						foreach (var property in properties)
						{
							if (property.Value == null) continue;

							if (property.Value is JArray array)
							{
								var writtenItems = written?[property.Name] as JArray;
								for (int i = 0; i < array.Count; i++)
								{
									var itemError = AddMultipartPart(content, fileStreams, property.Name, array[i]?.ToString(), MayReadFiles(writtenItems?.ElementAtOrDefault(i)));
									if (itemError != null) return (null, itemError, null);
								}
								continue;
							}

							var error = AddMultipartPart(content, fileStreams, property.Name, property.Value.ToString(), MayReadFiles(written?[property.Name]));
							if (error != null) return (null, error, null);
						}
						if (headers != null)
						{
							foreach (var header in headers)
							{
								request.Headers.TryAddWithoutValidation(header.Key, header.Value?.ToString());
							}
						}
						request.Headers.UserAgent.ParseAdd("plang v0.1");
						if (!doNotSignRequest)
						{
							//await SignRequest(request);
						}
						//request.Content.Headers.ContentType = "multipart/form-data";
						request.Content = content;
						try
						{
							Dictionary<string, object?> requestValue = new();
							requestValue.Add("Headers", content.Headers);
							requestValue.Add("Url", url);
							Properties returnProperties = new();
							var requestPropertyOv = new Runtime.ObjectValue("Request", requestValue);
							returnProperties.Add(requestPropertyOv);

							using (var response = await httpClient.SendAsync(request))
							{
								string responseBody = await response.Content.ReadAsStringAsync();

								if (response.Content.Headers.ContentType != null && response.Content.Headers.ContentType.MediaType == "application/json")
								{
									var responseObj = GetHttpResponse(returnProperties, response);
									return (JsonConvert.DeserializeObject(responseBody), null, responseObj);
								}
								else if (response.Content.Headers.ContentType != null && IsXml(response.Content.Headers.ContentType.MediaType))
								{
									// todo: here we convert any xml to json so user can use JSONPath to get the content. 
									// better/faster would be to return the xml object, then when user wants to use json path, it uses xpath.
									XmlDocument xmlDoc = new XmlDocument();
									xmlDoc.LoadXml(responseBody);

									string jsonString = JsonConvert.SerializeXmlNode(xmlDoc, Newtonsoft.Json.Formatting.Indented, true);
									var responseObj = GetHttpResponse(returnProperties, response);
									return (JsonConvert.DeserializeObject(jsonString), null, responseObj);

								}

								var resObj = GetHttpResponse(returnProperties, response);
								return (responseBody, null, resObj);
							}
						}
						finally
						{
							foreach (var stream in fileStreams) stream.Dispose();
							if (httpClient != null) httpClient.Dispose();
						}
					}
				}

			}
		}

		/// <summary>The data of the step as it was written, before the variables in it were filled in.</summary>
		private JObject? WrittenMultipartData()
		{
			var written = function?.Parameters?.FirstOrDefault(p => p.Name == "data")?.Value;
			try
			{
				return written == null ? null : JObject.Parse(written.ToString()!);
			}
			catch (JsonException)
			{
				return null;
			}
		}

		/// <summary>
		/// A file on the disk is read only when the step itself starts the part with @ (`file=@%path%;type=image/png`). A value that
		/// starts with @ because a variable held it (text a person typed) cannot make the app read a file: it is an attachment only
		/// when what follows @ is the content itself, in base64; any other text is sent as text.
		/// </summary>
		private static bool MayReadFiles(JToken? written) => written?.ToString().StartsWith("@") == true;

		private IError? AddMultipartPart(MultipartFormDataContent content, List<Stream> fileStreams, string name, string? value, bool mayReadFiles)
		{
			if (value == null) return null;

			if (!value.StartsWith("@"))
			{
				content.Add(new StringContent(value), name);
				return null;
			}

			// "@<file or base64>;type=<mime>;name=<file name>", the options in any order; filename= is the same as name=.
			var parts = value.Substring(1).Split(';');
			string fileName = parts[0];
			string? typeValue = null;
			string? partName = null;

			foreach (var part in parts.Skip(1))
			{
				var option = part.Trim();
				if (option.StartsWith("type=", StringComparison.OrdinalIgnoreCase))
				{
					typeValue = option.Substring("type=".Length);
				}
				else if (option.StartsWith("name=", StringComparison.OrdinalIgnoreCase))
				{
					partName = option.Substring("name=".Length);
				}
				else if (option.StartsWith("filename=", StringComparison.OrdinalIgnoreCase))
				{
					partName = option.Substring("filename=".Length);
				}
			}

			Stream fileStream;
			if (mayReadFiles && fileSystem.File.Exists(fileName))
			{
				fileStream = fileSystem.FileStream.New(fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			}
			else if (IsBase64(fileName, out byte[]? bytes))
			{
				fileStream = new MemoryStream(bytes, 0, bytes.Length);
				fileName = partName ?? Guid.NewGuid().ToString();
			}
			else if (!mayReadFiles)
			{
				// Not content the value carries: a path in text that came from a variable is text.
				content.Add(new StringContent(value), name);
				return null;
			}
			else
			{
				return new ProgramError($"{fileName} could not be found", goalStep, function, StatusCode: 404);
			}
			fileStreams.Add(fileStream);

			var fileContent = new StreamContent(fileStream);
			if (!string.IsNullOrEmpty(typeValue))
			{
				fileContent.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(typeValue);
			}
			else
			{
				fileContent.Headers.ContentType = GetMimeTypeHeader(fileName);
			}

			content.Add(fileContent, name, partName ?? Path.GetFileName(fileName));
			return null;
		}

		private bool IsBase64(string value, out byte[]? bytes)
		{
			bytes = null;
			value = value.Trim();
			if (value.Length % 4 != 0)
			{
				return false;
			}

			try
			{
				bytes = Convert.FromBase64String(value);
				return true;
			}
			catch (FormatException)
			{
				return false;
			}
		}

		private System.Net.Http.Headers.MediaTypeHeaderValue GetMimeTypeHeader(string fileName)
		{
			string mimeType = MimeTypeHelper.GetMimeType(fileName);

			return System.Net.Http.Headers.MediaTypeHeaderValue.Parse(mimeType);
		}

		private bool IsXml(string? mediaType)
		{
			if (mediaType == null) return false;

			return (mediaType.Contains("application/xml") || mediaType.Contains("text/xml") || mediaType.Contains("application/rss+xml"));
		}

		[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
		public virtual async Task<(object? Data, IError? Error, Properties Properties)> Request(string url, string method, object? data = null, bool doNotSignRequest = false,
			Dictionary<string, object>? headers = null, string encoding = "utf-8", string contentType = "application/json", int timeoutInSeconds = 30)
		{

			var requestUrl = url;
			if (requestUrl == null)
			{
				return (null, new ProgramError("url cannot be empty", goalStep, function), null);
			}
			if (!requestUrl.ToString().ToLower().StartsWith("http"))
			{
				requestUrl = "https://" + requestUrl;
			}

			using var httpClient = httpClientFactory.CreateClient();
			var httpMethod = new HttpMethod(method);
			using var request = new HttpRequestMessage(httpMethod, requestUrl.ToString());

			if (headers != null)
			{
				foreach (var header in headers)
				{
					var value = header.Value;
					if (value != null)
					{
						request.Headers.TryAddWithoutValidation(header.Key, value.ToString());
					}
				}
			}

			if (appContext != null)
			{
				if (appContext.ContainsKey("!callback"))
				{
					request.Headers.TryAddWithoutValidation("!callback", JsonConvert.SerializeObject(appContext["!callback"]));
				}
				if (appContext.ContainsKey("!contract"))
				{
					request.Headers.TryAddWithoutValidation("!contract", JsonConvert.SerializeObject(appContext["!contract"]));
				}
			}
			if (request.Headers.Accept.Count == 0)
			{
				if (string.IsNullOrEmpty(contentType))
				{
					request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));
				}
				else
				{
					request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(contentType));
				}
			}
			Dictionary<string, object?> requestValue = new();
			request.Headers.UserAgent.ParseAdd("plang v0.1");
			if (data != null)
			{
				requestValue.Add("Encoding", encoding);
				requestValue.Add("Content-Type", contentType);

				if (contentType == "application/x-www-form-urlencoded")
				{
					await PutFormUrlEncoding(requestValue, data, request);
				}
				else
				{ 
					string? body = StringHelper.ConvertToString(data);

					requestValue.Add("Body", body);
					request.Content = new StringContent(body, System.Text.Encoding.GetEncoding(encoding), contentType);
				}
				
				
			}

			if (!doNotSignRequest)
			{
				await SignRequest(request);
			}

			httpClient.Timeout = new TimeSpan(0, 0, timeoutInSeconds);


			requestValue.Add("Headers", request.Headers);
			requestValue.Add("Url", url);
			Properties properties = new();
			var requestPropertyOv = new Runtime.ObjectValue("Request", requestValue);
			properties.Add(requestPropertyOv);

			var task = httpClient.SendAsync(request);
			try
			{

				using var response = await task;

				var mediaType = response.Content.Headers.ContentType?.MediaType;
				if (!response.IsSuccessStatusCode)
				{

					var result = await programFactory.GetProgram<SerializerModule.Program>(goalStep).Deserialize(response.Content.ReadAsStream(), mediaType);
					if (result.Error != null && result.Error.Key != "SerializerNotDefined") return (null, result.Error, GetHttpResponse(properties, response));


					string responseStr = await response.Content.ReadAsStringAsync();

					var obj = result.Object as Dictionary<string, object?>;
					if (obj == null)
					{
						if (string.IsNullOrEmpty(responseStr))
						{
							responseStr = $"{response.ReasonPhrase} ({(int)response.StatusCode})";
						}

						if (IsXml(response.Content.Headers.ContentType?.MediaType))
						{
							// todo: here we convert any xml to json so user can use JSONPath to get the content. 
							// better/faster would be to return the xml object, then when user wants to use json path, it uses xpath.
							XmlDocument xmlDoc = new XmlDocument();
							xmlDoc.LoadXml(Regex.Replace(responseStr, "<\\?xml.*?\\?>", "", RegexOptions.IgnoreCase));

							string jsonString = JsonConvert.SerializeXmlNode(xmlDoc, Newtonsoft.Json.Formatting.Indented, true);
							properties = GetHttpResponse(properties, response);
							return (JsonConvert.DeserializeObject(jsonString), null, properties);

						}



						properties = GetHttpResponse(properties, response);
						return (result.Object, new ProgramError(responseStr, goalStep, function, StatusCode: (int)response.StatusCode), properties);
					}

					var signatureJson = obj.FirstOrDefault(p => p.Key.Equals("signature", StringComparison.OrdinalIgnoreCase));
					if (signatureJson.Key != null)
					{
						var signature = await programFactory.GetProgram<IdentityModule.Program>(goalStep).VerifySignature(signatureJson.Value.ToString());
						if (signature.Error != null) return (obj.ToString(), signature.Error, GetHttpResponse(properties, response));

						if (appContext != null && signature.Signature != null)
						{
							appContext.AddOrReplace(ReservedKeywords.Signature, signature.Signature);
							appContext.AddOrReplace(ReservedKeywords.ServiceIdentity, signature.Signature.Identity);
						}
					}
					var responseJson = obj.FirstOrDefault(p => p.Key.Equals("response", StringComparison.OrdinalIgnoreCase));
					if (responseJson.Key != null)
					{
						var jsonRpc = JsonConvert.DeserializeObject<JsonRpcErrorResponse>(responseJson.Value.ToString());
						if (jsonRpc != null && jsonRpc.Error != null)
						{
							return (obj.ToString(), await GetError(jsonRpc.Error), GetHttpResponse(properties, response));
						}
					}

					if (string.IsNullOrEmpty(responseStr))
					{
						responseStr = $"{response.ReasonPhrase} ({(int)response.StatusCode})";
					}
					properties = GetHttpResponse(properties, response);
					return (null, new ProgramError(responseStr, goalStep, function, Key: response.ReasonPhrase ?? "HttpError", StatusCode: (int)response.StatusCode), properties);
				}
				var bytes = await response.Content.ReadAsByteArrayAsync();

				if (!IsTextResponse(mediaType))
				{
					properties = GetHttpResponse(properties, response);
					return (bytes, null, properties);
				}

				// The encoding the step asks for, else the charset of the Content-Type header, else UTF-8 when the bytes are valid
				// UTF-8, and only otherwise a guess. utf-8 is what a step that names none holds, so it asks for nothing.
				var asked = ResponseDecoder.GetEncoding(encoding);
				var decoded = ResponseDecoder.Decode(bytes, asked != null && asked.CodePage != 65001 ? encoding : response.Content.Headers.ContentType?.CharSet);
				var enc = decoded.Encoding;
				if (decoded.Details != null)
				{
					List<string> charsetProp = new();
					foreach (var detail in decoded.Details)
					{
						charsetProp.Add(detail);
					}

					properties.Add(new ObjectValue("charsets", charsetProp));
				}

				// Ensure non-UTF encodings are available
				Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

				string responseBody = decoded.Text;


				//string responseBody = await response.Content.ReadAsStringAsync();
				if (response.Content.Headers.ContentType?.MediaType == "application/json" && JsonHelper.IsJson(responseBody))
				{
					properties = GetHttpResponse(properties, response);
					properties.Add(new ObjectValue("Encoding", enc));
					try
					{
						return (JsonConvert.DeserializeObject(responseBody), null, properties);
					}
					catch (Exception ex)
					{
						return (null, new ProgramError(ex.Message, goalStep, function), properties);
					}
				}
				else if (IsXml(response.Content.Headers.ContentType?.MediaType))
				{
					try
					{
						// todo: here we convert any xml to json so user can use JSONPath to get the content. 
						// better/faster would be to return the xml object, then when user wants to use json path, it uses xpath.
						XmlDocument xmlDoc = new XmlDocument();
						xmlDoc.LoadXml(Regex.Replace(responseBody, "<\\?xml.*?\\?>", "", RegexOptions.IgnoreCase));
						properties.Add(new ObjectValue("Encoding", enc));
						string jsonString = JsonConvert.SerializeXmlNode(xmlDoc, Newtonsoft.Json.Formatting.Indented, true);
						properties = GetHttpResponse(properties, response);
						return (JsonConvert.DeserializeObject(jsonString), null, properties);
					} catch (Exception ex)
					{
						Console.WriteLine($"Error on xml response:{responseBody}");

						return (responseBody, new ProgramError(ex.Message, Exception: ex), properties);
					}

				}
				properties = GetHttpResponse(properties, response);
				properties.Add(new ObjectValue("Encoding", enc));
				return (responseBody, null, properties);

			}
			catch (System.Net.Http.HttpRequestException ex)
			{
				int statusCode = (int?)ex.StatusCode ?? 503;
				// "Resource temporarily unavailable" is the text of both a failed name lookup and a refused connect;
				// the kind of failure and the socket error tell them apart.
				string kind = ex.HttpRequestError.ToString();
				if (ex.InnerException is System.Net.Sockets.SocketException socketEx)
				{
					kind += $", socket {socketEx.SocketErrorCode} ({socketEx.NativeErrorCode})";
				}
				return (null, new ProgramError($"{ex.Message} [{kind}]", goalStep, function, StatusCode: statusCode), properties);
			}
			catch (Exception ex)
			{
				return (null, new ProgramError(ex.Message, goalStep, function, Exception: ex), null);
			}


		}

		private async Task PutFormUrlEncoding(Dictionary<string, object?> requestValue, object data, HttpRequestMessage request)
		{
			// Convert data to form-urlencoded format
			IEnumerable<KeyValuePair<string, string>> formData;

			if (data is Dictionary<string, object> dict)
			{
				formData = dict.Select(kvp => new KeyValuePair<string, string>(
					kvp.Key,
					kvp.Value?.ToString() ?? ""));
			}
			else if (data is IDictionary<string, string> stringDict)
			{
				formData = stringDict;
			}
			else
			{
				// Try to deserialize JSON to dictionary
				var json = StringHelper.ConvertToString(data);
				var parsed = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
				formData = parsed?.Select(kvp => new KeyValuePair<string, string>(
					kvp.Key,
					kvp.Value?.ToString() ?? "")) ?? [];
			}

			request.Content = new FormUrlEncodedContent(formData);
			requestValue.Add("Body", await request.Content.ReadAsStringAsync());
		}

		private async Task<IError?> GetError(JsonRpcError error)
		{
			if (error.Code == 402)
			{
				var paymentRequest = JsonConvert.DeserializeObject<PaymentRequest>(error.Data.ToString());

				return new PaymentRequestError(goalStep, paymentRequest.contract, error.Message, Callback: paymentRequest.Callback);
			}

			var param = new Dictionary<string, object?>();
			param.Add("data", error.Data);
			return new ProgramError(error.Message, goalStep, function, param, "HttpError");
		}

		private static Dictionary<string, object?> GetHeadersObject(HttpHeaders headers)
		{

			Dictionary<string, object?> headerDict = new();
			foreach (var item in headers)
			{
				if (headerDict.ContainsKey(item.Key))
				{
					object obj;
					if (item.Value.FirstOrDefault() is string str)
					{
						obj = new List<string?> { str, item.Value.ToString() };
					}
					else
					{
						obj = item.Value.FirstOrDefault();
					}

					headerDict[item.Key] = obj;
				}
				else
				{
					headerDict.Add(item.Key, item.Value.ToList());
				}
			}
			return headerDict;
		}
		private static Properties GetHttpResponse(Properties properties, HttpResponseMessage response)
		{
			var httpResponse = new Models.HttpResponse()
			{
				IsSuccess = response.IsSuccessStatusCode,
				ReasonPhrase = response.ReasonPhrase,
				StatusCode = (int)response.StatusCode
			};

			httpResponse.Headers = GetHeadersObject(response.Headers);
			httpResponse.ContentHeaders = GetHeadersObject(response.Content.Headers);

			properties.Add(new Runtime.ObjectValue("Response", httpResponse));
			return properties;
		}

		private bool IsTextResponse(string? mediaType)
		{
			if (mediaType == null) return false;

			if (mediaType.Contains("text/") || mediaType.Contains("/text")) return true;

			if (mediaType.Contains("application/"))
			{
				string[] possibleTextTypes = { "json", "xml", "text", "html", "javascript", "x-yaml", "rtf", "toml", "x-latex", "sgml", "ecmascript", "x-sh", "x-perl", "x-python", "x-ruby" };
				foreach (var item in possibleTextTypes)
				{
					if (mediaType.Contains(item)) return true;
				}
			}
			return false;
		}

		private async Task SignRequest(HttpRequestMessage request)
		{

			if (request.RequestUri == null) return;

			string method = request.Method.Method;
			string url = request.RequestUri.PathAndQuery;
			string[] contracts = ["C0"];
			// The signature carries the hash of the body bytes exactly as they are sent, which is what the receiving
			// webserver hashes. No body, no data in the signature.
			byte[]? body = null;

			if (request.Content != null)
			{
				body = await request.Content.ReadAsByteArrayAsync();
			}

			var headers = new Dictionary<string, object>();
			headers.Add("url", url);
			headers.Add("method", method);

			var identity = programFactory.GetProgram<Modules.IdentityModule.Program>(goalStep);
			var signature = await identity.Sign(body, contracts: contracts.ToList(), headers: headers);
			var json = JsonConvert.SerializeObject(signature);
			//var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));

			request.Headers.TryAddWithoutValidation("X-Signature", json);

		}


	}
}
