using Newtonsoft.Json;

namespace PLang.Models
{
	public class LlmMessage
	{
		public LlmMessage() { }
		public LlmMessage(string role, List<LlmContent> content)
		{
			if (role != "system" && role != "assistant" && role != "user")
			{
				throw new Exception($"role '{role}' is not valid. Only system, assistant, user is valid");
			}

			this.Role = role;
			this.Content = content;
		}
		public LlmMessage(string role, string content)
		{
			this.Role = role;
			this.Content = new List<LlmContent>() { new LlmContent(content) };
		}
		[JsonProperty("role")]
		public string Role { get; set; }
		[JsonProperty("content")]
		[JsonConverter(typeof(LlmContentListConverter))]
		public List<LlmContent> Content { get; set; }
	}

	/// <summary>
	/// The content of a message is a list of parts, but a message written as {"role":"user","content":"text"} (the form the
	/// LLM APIs accept) or with one part as an object is read as that list too.
	/// </summary>
	public class LlmContentListConverter : JsonConverter<List<LlmContent>>
	{
		public override List<LlmContent>? ReadJson(JsonReader reader, Type objectType, List<LlmContent>? existingValue, bool hasExistingValue, JsonSerializer serializer)
		{
			var token = Newtonsoft.Json.Linq.JToken.Load(reader);
			switch (token.Type)
			{
				case Newtonsoft.Json.Linq.JTokenType.Null:
					return null;
				case Newtonsoft.Json.Linq.JTokenType.String:
					return new List<LlmContent> { new LlmContent((string?)token ?? "") };
				case Newtonsoft.Json.Linq.JTokenType.Object:
					return new List<LlmContent> { ReadPart(token, serializer) };
				default:
					return token.Children().Select(part => part.Type == Newtonsoft.Json.Linq.JTokenType.String ? new LlmContent((string?)part ?? "") : ReadPart(part, serializer)).ToList();
			}
		}

		private static LlmContent ReadPart(Newtonsoft.Json.Linq.JToken part, JsonSerializer serializer)
		{
			var text = (string?)part["text"] ?? "";
			var type = (string?)part["type"] ?? "text";
			var imageUrl = part["image_url"] is { Type: not Newtonsoft.Json.Linq.JTokenType.Null } image ? image.ToObject<ImageUrl>(serializer) : null;
			return new LlmContent(text, type, imageUrl);
		}

		public override void WriteJson(JsonWriter writer, List<LlmContent>? value, JsonSerializer serializer)
		{
			writer.WriteStartArray();
			foreach (var part in value ?? new List<LlmContent>()) serializer.Serialize(writer, part);
			writer.WriteEndArray();
		}
	}
	public class LlmContent
	{
		public LlmContent(string text, string type = "text", ImageUrl? imageUrl = null)
		{
			this.Text = text;
			this.Type = type;
			this.ImageUrl = imageUrl;
		}
		[JsonProperty("type")]
		public string Type = "text";
		[JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
		public string Text { get; set; }
		[JsonProperty("image_url", NullValueHandling = NullValueHandling.Ignore)]
		public ImageUrl ImageUrl { get; set; }
	}

	public class ImageUrl
	{
		public ImageUrl(string url) {
			this.Url = url;
		}
		[JsonProperty("url")]
		public string Url { get; set; }
	}
}
