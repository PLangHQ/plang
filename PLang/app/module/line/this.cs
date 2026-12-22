using System.Text.Json;

namespace app.module.line;

/// <summary>
/// A command line's words, read once, before any app is made: the one word that is no property is the goal
/// (<c>build</c> first is <c>--build</c>); a <c>--path[=value]</c> is a write at that path on the app (a bare one is
/// true); a <c>name=value</c> is a variable. A value written as an object or a list runs on over the words after it until
/// it is whole. What run the line says — a build, a test run, else a run — is known from its words (<see cref="Mode"/>);
/// its values are typed when the app it starts asks for them, json when they are (text when they aren't). A line it can't
/// read — a second goal, a setting's path written as the goal, one property written twice, in any case — is refused when
/// it is read: an AppException carrying ArgumentRefused, naming the word and the form that says what was meant.
/// </summary>
internal sealed class @this
{
    /// <summary>The goal the line names; null when it names none.</summary>
    internal string? Goal { get; }

    /// <summary>The run the line says, by what its writes leave on the app: a build when they leave <c>build</c> on, else
    /// a test run when they leave <c>test</c> on, else a run. A write is read as the app's own write reads it (a bare word
    /// is on, a bool is whether, null is no node, an object its members, a write under the node makes it on); a value
    /// the node can't be made from refuses the line.</summary>
    internal global::app.Mode Mode { get; }

    // each property as written: its name, and its value's raw text (null for a bare --flag, which is true)
    private readonly List<(string Name, string? Raw)> _settings = new();
    private readonly List<(string Name, string? Raw)> _variables = new();

    internal @this(string[] words)
    {
        if (words.Length > 0 && words[0].Equals("build", StringComparison.OrdinalIgnoreCase)) words = ["--build", .. words[1..]];

        bool IsProperty(string word) => !string.IsNullOrWhiteSpace(word) && (word.StartsWith("--") || word.Contains('='));

        // a dotted word that is no path (no separator, not ./ or ../, not a .goal): a setting's path missing its --
        bool IsSettingPath(string word)
            => word.Contains('.') && !word.StartsWith('.') && !word.Contains('/') && !word.Contains('\\')
               && !word.EndsWith(".goal", StringComparison.OrdinalIgnoreCase);

        // a value as written: an object or a list runs on over the words after it until a json reader finds it whole (or
        // the words end)
        string Whole(string raw, ref int at)
        {
            if (!raw.StartsWith('{') && !raw.StartsWith('[')) return raw;
            var whole = raw;
            while (!IsWhole(whole) && at + 1 < words.Length) whole += " " + words[++at];
            return whole;
        }

        // the run's two mode words as the line's writes leave them: null while nothing made the node, else whether it is on
        bool? build = null, test = null;
        for (var i = 0; i < words.Length; i++)
        {
            var word = words[i];
            if (!IsProperty(word))
            {
                if (Goal != null)
                    throw new global::app.error.AppException(Refused($"'{word}' is a second goal: the line names one goal, '{Goal}'. A value is {word}=…, a setting --{word}=…."));
                if (IsSettingPath(word))
                    throw new global::app.error.AppException(Refused($"'{word}' is no goal: a setting is written --{word}=…, a value {word}=…."));
                Goal = word;
                continue;
            }
            var flag = word.StartsWith("--");
            if (flag) word = word[2..];
            var equals = word.IndexOf('=');
            var name = equals < 0 ? word : word[..equals];
            var raw = equals < 0 ? null : Whole(word[(equals + 1)..], ref i);
            // each name as written, read in any case: one written again, in any case, is refused
            var held = flag ? _settings : _variables;
            if (held.Any(entry => string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new global::app.error.AppException(Refused($"'{(flag ? "--" : "")}{name}' is written twice: write it once."));
            held.Add((name, raw));
            if (!flag) continue;
            var path = name.StartsWith("app.", StringComparison.OrdinalIgnoreCase) ? name[4..] : name;
            Write(path, raw, ref build, "build");
            Write(path, raw, ref test, "test");
        }
        Mode = build == true ? global::app.Mode.Build : test == true ? global::app.Mode.Test : global::app.Mode.Run;

        // What the app's write at path does to the mode word node, by the same rule (start's Write): a value at the node
        // itself is a bool (whether it is on), null (no node), or an object (its members, each written at node.member);
        // any other the node can't be made from, and the line is refused as the app would refuse it. A write at
        // node.enabled is the bool it reads as; any other write under the node makes it, on.
        void Write(string path, string? raw, ref bool? on, string node)
        {
            if (path.Equals(node, StringComparison.OrdinalIgnoreCase))
            {
                var value = Unquoted(raw);
                switch (raw is null ? JsonTokenType.True : Token(value))
                {
                    case JsonTokenType.True: on = true; return;
                    case JsonTokenType.False: on = false; return;
                    case JsonTokenType.Null: on = null; return;
                    case JsonTokenType.StartObject:
                        foreach (var (member, inner) in Members(value!)) Write($"{node}.{member}", inner, ref on, node);
                        return;
                    default:
                        throw new global::app.error.AppException(Refused(
                            $"'--{path}={raw}' can't be written: {node} is on or off (--{node}, --{node}=false) or its members (--{node}.<member>=…)."));
                }
            }
            if (!path.StartsWith(node + ".", StringComparison.OrdinalIgnoreCase)) return;
            on ??= true;
            if (path.Equals(node + ".enabled", StringComparison.OrdinalIgnoreCase))
                on = raw is null || (bool.TryParse(Unquoted(raw), out var enabled) && enabled);
        }

        // whether text is one json value, whole: a json reader at the command line's perimeter, reading no app's types
        bool IsWhole(string text) => Token(text) is not null;
    }

    // a value as its words write it: an object or a list as it is, anything else with its shell quotes off
    private static string? Unquoted(string? raw)
        => raw is null || raw.StartsWith('{') || raw.StartsWith('[') ? raw
         : raw.Length > 1 && ((raw[0] == '"' && raw[^1] == '"') || (raw[0] == '\'' && raw[^1] == '\'')) ? raw[1..^1] : raw;

    // the json value text is, by its first token, when text is one json value, whole; null when it is none (it is text)
    private static JsonTokenType? Token(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(text));
        try
        {
            if (!reader.Read()) return null;
            var token = reader.TokenType;
            return reader.TrySkip() && !reader.Read() ? token : null;
        }
        catch (JsonException) { return null; }
    }

    // an object's members as written: each name, and its value's raw json
    private static IEnumerable<(string Name, string Raw)> Members(string json)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
        var members = new List<(string, string)>();
        var reader = new Utf8JsonReader(bytes);
        reader.Read();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var name = reader.GetString()!;
            reader.Read();
            var start = (int)reader.TokenStartIndex;
            reader.Skip();
            members.Add((name, System.Text.Encoding.UTF8.GetString(bytes, start, (int)reader.BytesConsumed - start)));
        }
        return members;
    }

    /// <summary>The paths it writes on the app (<c>debug.setting.goal</c>), each with its value, typed in
    /// <paramref name="context"/>.</summary>
    internal global::app.type.item.dict.@this Setting(global::app.actor.context.@this context) => Typed(_settings, context);

    /// <summary>The variables it gives the app's user (<c>name=x</c>), typed in <paramref name="context"/>.</summary>
    internal global::app.type.item.dict.@this Variable(global::app.actor.context.@this context) => Typed(_variables, context);

    // each entry's value as json reads it (a number, a bool, null, an object, a list), else text, its shell quotes off; a
    // bare flag is true
    private static global::app.type.item.dict.@this Typed(List<(string Name, string? Raw)> entries, global::app.actor.context.@this context)
    {
        var types = context.App.type.list;
        var text = types[typeof(global::app.type.item.text.@this)];
        var json = types["item"].kind["json"]!;
        var dict = new global::app.type.item.dict.@this(types[typeof(global::app.type.item.dict.@this)]);

        foreach (var (name, raw) in entries)
        {
            var value = Unquoted(raw);
            dict = dict.Set(name, value is null ? new global::app.type.item.@bool.@this(true, types[typeof(global::app.type.item.@bool.@this)])
                : Token(value) is null ? new global::app.type.item.text.@this(value, text)
                : json.Parse(value, context));
        }
        return dict;
    }

    /// <summary>What a line can't be read as, why: the run's answer (ArgumentRefused).</summary>
    internal global::app.error.@this Refused(string why) => new(why, "ArgumentRefused", 400);
}
