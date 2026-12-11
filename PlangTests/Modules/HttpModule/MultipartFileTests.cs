using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using NSubstitute;
using PLang.Modules.HttpModule;
using System.Net;
using System.Net.Http;
using System.Reflection;
using static PLang.Modules.BaseBuilder;

namespace PLangTests.Modules.HttpModule
{
	// A part of a multipart post is a file only when the step starts it with @, not when a variable held text that starts with @.
	[TestClass]
	public class MultipartFileTests : BasePLangTest
	{
		private sealed class CaptureHandler : HttpMessageHandler
		{
			public string Body = "";

			protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
			{
				Body = await request.Content!.ReadAsStringAsync(cancellationToken);
				return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") };
			}
		}

		private async Task<string> Post(string written, string filled)
		{
			base.Initialize();
			container.RegisterInstance(appContext);
			fileSystem.AddFile("/public.txt", new System.IO.Abstractions.TestingHelpers.MockFileData("PUBLIC-CONTENT"));
			fileSystem.AddFile("/secret.txt", new System.IO.Abstractions.TestingHelpers.MockFileData("SECRET-CONTENT"));

			var handler = new CaptureHandler();
			httpClientFactory.CreateClient().Returns(new HttpClient(handler));
			var program = new Program(fileSystem, httpClientFactory, programFactory, variableHelper);

			var function = new GenericFunction("", "PostMultipartFormData", [new Parameter("System.Object", "data", JObject.Parse(written))], null);
			typeof(PLang.Modules.BaseProgram).GetField("function", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(program, function);

			var (_, error, _) = await program.PostMultipartFormData("http://example.org/", JObject.Parse(filled));
			Assert.IsNull(error, error?.Message);
			return handler.Body;
		}

		[TestMethod]
		public async Task AtWrittenInTheStepReadsTheFile()
		{
			var body = await Post("{\"file\":\"@/public.txt\"}", "{\"file\":\"@/public.txt\"}");

			StringAssert.Contains(body, "PUBLIC-CONTENT");
		}

		[TestMethod]
		public async Task AtWrittenInTheStepWithAVariableAfterItReadsTheFile()
		{
			var body = await Post("{\"file\":\"@%path%;type=text/plain\"}", "{\"file\":\"@/public.txt;type=text/plain\"}");

			StringAssert.Contains(body, "PUBLIC-CONTENT");
		}

		[TestMethod]
		public async Task AtFromAVariableIsText()
		{
			var body = await Post("{\"file\":\"%typed%\"}", "{\"file\":\"@/secret.txt\"}");

			Assert.IsFalse(body.Contains("SECRET-CONTENT"));
			StringAssert.Contains(body, "@/secret.txt");
		}

		[TestMethod]
		public async Task Base64FromAVariableIsAnAttachment()
		{
			var content = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("CALENDAR-CONTENT"));
			var body = await Post("{\"attachment\":\"%attachments%\"}", "{\"attachment\":\"@" + content + ";type=text/calendar;name=x.ics\"}");

			StringAssert.Contains(body, "CALENDAR-CONTENT");
			StringAssert.Contains(body, "x.ics");
		}

		[TestMethod]
		public async Task Base64InAListFromAVariableIsAnAttachment()
		{
			var content = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("CALENDAR-CONTENT"));
			var body = await Post("{\"attachment\":\"%files%\"}", "{\"attachment\":[\"@" + content + ";type=text/calendar;name=x.ics\"]}");

			StringAssert.Contains(body, "CALENDAR-CONTENT");
		}

		[TestMethod]
		public async Task AtFromAVariableInAListIsText()
		{
			var body = await Post("{\"files\":[\"@/public.txt\",\"%typed%\"]}", "{\"files\":[\"@/public.txt\",\"@/secret.txt\"]}");

			StringAssert.Contains(body, "PUBLIC-CONTENT");
			Assert.IsFalse(body.Contains("SECRET-CONTENT"));
		}
	}
}
