using System.Text.Json;
using System.Text.Json.Serialization;

namespace app.type.item.kind.json;

/// <summary>
/// Reads and writes a <c>path</c> that System.Text.Json meets inside a C# object: read, it is made in the context
/// the converter was made with; written, it is its location as text.
/// </summary>
public sealed class Converter : JsonConverterFactory
{
    private readonly global::app.actor.context.@this? _context;

    /// <summary>Write-only — a path writes its typed location with no context; reading a path
    /// needs the reader's context to resolve it, so a read through this form fails by name.</summary>
    public Converter() { _context = null; }
    public Converter(global::app.actor.context.@this context) { _context = context; }

    // Only a slot typed path itself; one typed a subclass of it is System.Text.Json's own to write.
    public override bool CanConvert(System.Type typeToConvert)
        => typeToConvert == typeof(global::app.type.item.path.@this);

    public override JsonConverter? CreateConverter(System.Type typeToConvert, JsonSerializerOptions options)
        => new PathConverter(_context);

    /// <summary>
    /// A path's own converter: reads its text, or the bag a Data writes it as; writes its text.
    /// </summary>
    private sealed class PathConverter : JsonConverter<global::app.type.item.path.@this>
    {
        private readonly global::app.actor.context.@this? _context;
        public PathConverter(global::app.actor.context.@this? context) { _context = context; }

        public override global::app.type.item.path.@this? Read(ref Utf8JsonReader reader, System.Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return null;
            string? raw;
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                // The Data wire writes a path as its property bag {scheme, relative}
                // (domain types ride the wire as property bags); the CLR-graph writer
                // below emits the bare string. Read accepts both — the relative slot
                // is the location, resolved through the same reader as the string form.
                using var doc = JsonDocument.ParseValue(ref reader);
                raw = doc.RootElement.TryGetProperty("relative", out var rel) ? rel.GetString()
                    : doc.RootElement.TryGetProperty("raw", out var rw) ? rw.GetString()
                    : null;
            }
            else if (reader.TokenType == JsonTokenType.String)
            {
                raw = reader.GetString();
            }
            else
            {
                throw new JsonException($"Expected string or object for path, got {reader.TokenType}");
            }
            if (string.IsNullOrEmpty(raw)) return null;

            // The path type makes itself from the raw string, in the context this converter was made with: its scheme
            // decides which path it is.
            if (_context is null)
                throw new JsonException($"cannot read path '{raw}' — this converter is write-only (no reader context to resolve it with).");
            return global::app.type.item.path.@this.Resolve(raw!, _context);
        }

        /// <summary>A path writes its typed location — as written, or derived from it — the same
        /// face it shows everywhere; the install root never reaches the wire.</summary>
        public override void Write(Utf8JsonWriter writer, global::app.type.item.path.@this value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.ToString());
    }
}
