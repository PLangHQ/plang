using System.Text.Json;
using app.type.format;

namespace app.type.item.kind.json;

/// <summary>
/// JSON implementation of <see cref="IWriter"/> — wraps a
/// <see cref="Utf8JsonWriter"/>: native JSON tokens for primitives, JSON arrays
/// and objects for structure.
///
/// <para>The writer never reflects: each value (a Data's record too) writes itself
/// through its own <c>Output</c>.</para>
/// </summary>
public sealed class Writer : IWriter
{
    private readonly Utf8JsonWriter _writer;

    /// <summary>A json writer over <paramref name="writer"/>, for <paramref name="view"/>, asked by
    /// <paramref name="context"/>; its kind item's <c>json</c> among the asker's types. Bare json shows a Data's value
    /// only (the record door writes nothing).</summary>
    public Writer(Utf8JsonWriter writer, global::app.View view, global::app.actor.context.@this context)
    {
        _writer = writer;
        View = view;
        Context = context;
        Kind = context.App.type.list["item"].kind["json"]!;
    }

    public global::app.type.kind.@this Kind { get; }
    public global::app.View View { get; }
    public global::app.actor.context.@this Context { get; }

    /// <summary>A value written as json: its json look (characters that already are json pasted), else its own write.</summary>
    public System.Threading.Tasks.ValueTask Write(global::app.type.item.@this value) => value.Write(this);

    public void Null() => _writer.WriteNullValue();
    public void Bool(bool value) => _writer.WriteBooleanValue(value);
    public void Int(int value) => _writer.WriteNumberValue(value);
    public void Long(long value) => _writer.WriteNumberValue(value);
    public void Float(float value) => _writer.WriteNumberValue(value);
    public void Double(double value) => _writer.WriteNumberValue(value);
    public void String(string value) => _writer.WriteStringValue(value);
    // Verbatim — raw json (object/number) rides inline, unquoted; its own nesting counts where it lands. Alone it is the
    // whole document, as it came. Inside another the space around it is no part of the value: one that reads it back holds
    // the value alone, and would hash another.
    public void Raw(string value)
    {
        Deeper(Nesting(System.Text.Encoding.UTF8.GetBytes(value)));
        var characters = System.MemoryExtensions.AsSpan(value);
        // counting how deep it goes read all of it, so it is json
        _writer.WriteRawValue(_writer.CurrentDepth == 0 ? characters : System.MemoryExtensions.Trim(characters, " \t\r\n"), skipInputValidation: true);
    }

    /// <summary>Json that is bytes, each as it is; its own nesting counts where it lands.</summary>
    public void Raw(byte[] value)
    {
        Deeper(Nesting(value));
        _writer.WriteRawValue(value, skipInputValidation: true);
    }
    // a datetime is its round-trip text, written as any text is (the encoder applies): the same characters as the text
    // read back from it, so a signed datetime and that text hash alike
    public void DateTime(System.DateTime value) => _writer.WriteStringValue(value.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
    public void DateTimeOffset(System.DateTimeOffset value) => _writer.WriteStringValue(value.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
    public void TimeSpan(System.TimeSpan value) => _writer.WriteStringValue(value.ToString("c"));
    public void Guid(System.Guid value) => _writer.WriteStringValue(value);
    public void Enum(System.Enum value) => _writer.WriteStringValue(value.ToString());
    public void Decimal(decimal value) => _writer.WriteNumberValue(value);
    // A text's bytes are the text they spell; any other bytes are base64.
    public void Bytes(byte[] value, global::app.type.kind.@this kind)
    {
        if (kind.IsText) _writer.WriteStringValue(System.Text.Encoding.UTF8.GetString(value));
        else _writer.WriteBase64StringValue(value);
    }

    public void BeginArray(int count)
    {
        Deeper();
        _writer.WriteStartArray();
    }
    public void EndArray() => _writer.WriteEndArray();

    public void BeginObject()
    {
        Deeper();
        _writer.WriteStartObject();
    }

    // As deep as plang's readers read (System.Text.Json's reader default): a reader recurses per level, so a value
    // deeper than that is refused here, where it is written, never sent for a reader to fail on.
    // Signatures over each other go a level down each, and a reader recurses into none: whoever writes them gives the json
    // writer that many levels more than it goes by itself, and the value's own are counted without them.
    private int Depth => 64 + System.Math.Max(0, _writer.Options.MaxDepth - Deepest);

    /// <summary>How deep .NET's json writer goes when it is told nothing.</summary>
    internal const int Deepest = 1000;

    // So many levels further in (one, for an object or array begun here), or why not.
    private void Deeper(int levels = 1)
    {
        if (_writer.CurrentDepth + levels > Depth)
            throw new global::app.error.AppException(new global::app.error.@this(
                $"a value nested deeper than {Depth} levels can't be written: plang's readers read {Depth} levels", "ValueTooDeep", 400));
    }

    // How deep the objects and arrays in a json slice go, as json's own reader counts them.
    private int Nesting(byte[] json)
    {
        var reader = new System.Text.Json.Utf8JsonReader(json,
            new System.Text.Json.JsonReaderOptions { MaxDepth = int.MaxValue });
        var deepest = 0;
        while (reader.Read())
            if (reader.TokenType is System.Text.Json.JsonTokenType.StartObject or System.Text.Json.JsonTokenType.StartArray)
                deepest = System.Math.Max(deepest, reader.CurrentDepth + 1);
        return deepest;
    }
    public void Name(string name) => _writer.WritePropertyName(name);
    public void EndObject() => _writer.WriteEndObject();
}
