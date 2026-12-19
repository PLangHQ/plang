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

    /// <summary>The run the line says: a build when it writes on <c>build</c>, else a test run when it writes on
    /// <c>test</c> (a write there turns testing on), else a run; <c>--build=false</c>, <c>--test=false</c> say none.</summary>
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

        var mode = global::app.Mode.Run;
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
            if (flag) mode = Says(name, raw, mode);
        }
        Mode = mode;

        // the run a write at name says, after what the line said before it: a build over anything, a test run over a
        // run; a write of false says none
        global::app.Mode Says(string name, string? raw, global::app.Mode said)
        {
            if (string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase)) return said;
            var path = name.StartsWith("app.", StringComparison.OrdinalIgnoreCase) ? name[4..] : name;
            bool On(string node) => path.Equals(node, StringComparison.OrdinalIgnoreCase) || path.StartsWith(node + ".", StringComparison.OrdinalIgnoreCase);
            if (On("build")) return global::app.Mode.Build;
            if (On("test") && said == global::app.Mode.Run) return global::app.Mode.Test;
            return said;
        }

        // whether text is one json value, whole: a json reader at the command line's perimeter, reading no app's types
        bool IsWhole(string text)
        {
            var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(text));
            try { return reader.Read() && reader.TrySkip() && !reader.Read(); }
            catch (JsonException) { return false; }
        }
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

        global::app.type.item.@this? Json(string raw)
        {
            if (raw.Length == 0) return null;
            try { return json.Parse(raw, context); }
            catch (JsonException) { return null; }
        }

        foreach (var (name, raw) in entries)
        {
            global::app.type.item.@this value;
            if (raw is null) value = new global::app.type.item.@bool.@this(true, types[typeof(global::app.type.item.@bool.@this)]);
            else if (raw.StartsWith('{') || raw.StartsWith('[')) value = Json(raw) ?? new global::app.type.item.text.@this(raw, text);
            else
            {
                var unquoted = raw.Length > 1 && ((raw[0] == '"' && raw[^1] == '"') || (raw[0] == '\'' && raw[^1] == '\'')) ? raw[1..^1] : raw;
                value = Json(unquoted) ?? new global::app.type.item.text.@this(unquoted, text);
            }
            dict.Set(name, value);
        }
        return dict;
    }

    /// <summary>What a line can't be read as, why: the run's answer (ArgumentRefused).</summary>
    internal global::app.error.@this Refused(string why) => new(why, "ArgumentRefused", 400);
}
