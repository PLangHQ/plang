using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using PLang.Models;

namespace PLangTests.Models
{
	[TestClass]
	public class LlmMessageTests
	{
		[TestMethod]
		public void ContentWrittenAsAString_IsOneTextPart()
		{
			var message = JsonConvert.DeserializeObject<LlmMessage>("{\"role\":\"user\",\"content\":\"hello\"}")!;
			Assert.AreEqual(1, message.Content.Count);
			Assert.AreEqual("hello", message.Content[0].Text);
			Assert.AreEqual("text", message.Content[0].Type);
		}

		[TestMethod]
		public void ContentWrittenAsAnObject_IsOnePart()
		{
			var message = JsonConvert.DeserializeObject<LlmMessage>("{\"role\":\"user\",\"content\":{\"type\":\"text\",\"text\":\"hi\"}}")!;
			Assert.AreEqual("hi", message.Content.Single().Text);
		}

		[TestMethod]
		public void ContentWrittenAsAList_KeepsTheParts()
		{
			var json = "{\"role\":\"user\",\"content\":[{\"type\":\"text\",\"text\":\"a\"},{\"type\":\"image_url\",\"image_url\":{\"url\":\"http://x/y.png\"}}]}";
			var message = JsonConvert.DeserializeObject<LlmMessage>(json)!;
			Assert.AreEqual(2, message.Content.Count);
			Assert.AreEqual("http://x/y.png", message.Content[1].ImageUrl.Url);

			var again = JsonConvert.DeserializeObject<LlmMessage>(JsonConvert.SerializeObject(message))!;
			Assert.AreEqual("a", again.Content[0].Text);
		}
	}
}
