using System.Text.Json;

namespace app.module.line;

/// <summary>
/// A command line's words, read once: the one word that is no property is the goal (<c>build</c> first is
/// <c>--build</c>); a <c>--path[=value]</c> is a write at that path on the app (a bare one is true); a
/// <c>name=value</c> is a variable. Values are json (text when they aren't, an object or a list running on over the
/// words after it until it is whole). A line it can't read — a second goal, a setting's path written as the goal, one
/// property written twice in different case — is refused when it is read: an AppException carrying ArgumentRefused,
/// naming the word and the form that says what was meant.
/// </summary>
internal sealed class @this
{
    /// <summary>The goal the line names; null when it names none.</summary>
    internal global::app.type.item.text.@this? Goal { get; }

    /// <summary>The paths it writes on the app (<c>debug.setting.goal</c>), each with its value.</summary>
    internal global::app.type.item.dict.@this Setting { get; }

    /// <summary>The variables it gives the app's user (<c>name=x</c>).</summary>
    internal global::app.type.item.dict.@this Variable { get; }

    internal @this(string[] words, global::app.actor.context.@this context)
    {
        if (words.Length > 0 && words[0].Equals("build", StringComparison.OrdinalIgnoreCase)) words = ["--build", .. words[1..]];
        var types = context.App.type.list;
        var text = types[typeof(global::app.type.item.text.@this)];
        var json = types["item"].kind["json"]!;
        Setting = new(types[typeof(global::app.type.item.dict.@this)]);
        Variable = new(types[typeof(global::app.type.item.dict.@this)]);

        // a value as json reads it (a number, a bool, null, an object, a list); null when it is no json
        global::app.type.item.@this? Json(string raw)
        {
            if (raw.Length == 0) return null;
            try { return json.Parse(raw, context); }
            catch (JsonException) { return null; }
        }

        // a value as written: json, an object or a list running on over the words after it until it is whole; else
        // text, its shell quotes off
        global::app.type.item.@this Value(string raw, ref int at)
        {
            if (raw.StartsWith('{') || raw.StartsWith('['))
                for (var whole = raw; ; whole += " " + words[++at])
                {
                    if (Json(whole) is { } read) return read;
                    if (at + 1 >= words.Length) return new global::app.type.item.text.@this(whole, text);
                }
            if (raw.Length > 1 && ((raw[0] == '"' && raw[^1] == '"') || (raw[0] == '\'' && raw[^1] == '\''))) raw = raw[1..^1];
            return Json(raw) ?? new global::app.type.item.text.@this(raw, text);
        }

        // each property's name as first written, by its name in any case: one written again in another case is refused
        var written = new Dictionary<(string Name, bool IsFlag), string>(new Key());
        string? goal = null;
        for (var i = 0; i < words.Length; i++)
        {
            var word = words[i];
            if (!IsProperty(word))
            {
                if (goal != null)
                    throw new global::app.error.AppException(Refused($"'{word}' is a second goal: the line names one goal, '{goal}'. A value is {word}=…, a setting --{word}=…."));
                if (IsSettingPath(word))
                    throw new global::app.error.AppException(Refused($"'{word}' is no goal: a setting is written --{word}=…, a value {word}=…."));
                goal = word;
                continue;
            }
            var flag = word.StartsWith("--");
            if (flag) word = word[2..];
            var equals = word.IndexOf('=');
            var name = equals < 0 ? word : word[..equals];
            // a bare --path is true
            var value = equals < 0
                ? new global::app.type.item.@bool.@this(true, types[typeof(global::app.type.item.@bool.@this)])
                : Value(word[(equals + 1)..], ref i);
            if (written.TryGetValue((name, flag), out var before) && !string.Equals(before, name, StringComparison.Ordinal))
            {
                var dashes = flag ? "--" : "";
                throw new global::app.error.AppException(Refused(
                    $"'{dashes}{before}' and '{dashes}{name}' are one {(flag ? "setting" : "value")} written twice in different case: write it once."));
            }
            written[(name, flag)] = name;
            if (flag) Setting.Set(name, value);
            else Variable.Set(name, value);
        }
        if (goal != null) Goal = new(goal, text);
    }

    private static bool IsProperty(string word)
        => !string.IsNullOrWhiteSpace(word) && (word.StartsWith("--") || word.Contains('='));

    // A dotted word that is no path (no separator, not ./ or ../, not a .goal): a setting's path missing its --.
    private static bool IsSettingPath(string word)
        => word.Contains('.') && !word.StartsWith('.') && !word.Contains('/') && !word.Contains('\\')
           && !word.EndsWith(".goal", StringComparison.OrdinalIgnoreCase);

    // What the line can't be read as, why: the run's answer (ArgumentRefused).
    private static global::app.error.@this Refused(string why) => new(why, "ArgumentRefused", 400);

    // a property's key: its name whatever its case, and whether it is a flag
    private sealed class Key : IEqualityComparer<(string Name, bool IsFlag)>
    {
        public bool Equals((string Name, bool IsFlag) x, (string Name, bool IsFlag) y)
            => x.IsFlag == y.IsFlag && string.Equals(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string Name, bool IsFlag) key)
            => System.HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(key.Name), key.IsFlag);
    }
}
