using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using PLang.Services.OutputStream.Messages;

namespace PLangTests.Services.OutputStream
{
	// `write out {"a": %v%}, status code 402` can be built with the json as an object in Content.
	[TestClass]
	public class TextMessageContentTests
	{
		[TestMethod]
		public void ContentAsAnObjectIsTheJsonText()
		{
			var message = JsonConvert.DeserializeObject<TextMessage>("{\"Content\":{\"a\":\"1\",\"b\":2},\"StatusCode\":402}")!;

			Assert.AreEqual("{\"a\":\"1\",\"b\":2}", message.Content);
			Assert.AreEqual(402, message.StatusCode);
		}

		[TestMethod]
		public void ContentAsTextStaysText()
		{
			var message = JsonConvert.DeserializeObject<TextMessage>("{\"Content\":\"hello\"}")!;

			Assert.AreEqual("hello", message.Content);
		}

		[TestMethod]
		public void ContentAsAListIsTheJsonText()
		{
			var message = JsonConvert.DeserializeObject<TextMessage>("{\"Content\":[1,2]}")!;

			Assert.AreEqual("[1,2]", message.Content);
		}
	}
}
