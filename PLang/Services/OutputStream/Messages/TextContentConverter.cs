using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace PLang.Services.OutputStream.Messages;

/// <summary>
/// The content of a message is text. A step that writes json out (`write out {"a": %v%}, status code 402`) can be built with the
/// json as an object in Content; it is read as the json text, which is what the step wrote.
/// </summary>
public sealed class TextContentConverter : JsonConverter<string>
{
	public override string? ReadJson(JsonReader reader, Type objectType, string? existingValue, bool hasExistingValue, JsonSerializer serializer)
	{
		var token = JToken.Load(reader);
		return token.Type switch
		{
			JTokenType.Null => null,
			JTokenType.Object or JTokenType.Array => token.ToString(Formatting.None),
			_ => token.ToString()
		};
	}

	public override void WriteJson(JsonWriter writer, string? value, JsonSerializer serializer) => writer.WriteValue(value);
}
