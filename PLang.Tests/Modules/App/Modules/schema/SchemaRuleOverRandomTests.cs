using System.Text.Json.Nodes;
using Dict = global::app.type.item.dict.@this;
using Item = global::app.type.item.@this;
using Rows = global::app.type.item.list.@this;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md rows 12z and 8o (112): the rule itself, over random files and values with a fixed seed, so that it
/// holds for the shapes nobody thought of. A failure says the seed, the file and the value: enough to make an example of
/// it.
///
/// <para>A name has one shape wherever it stands, so no two parts of a file disagree about what a field is: <c>k</c>,
/// <c>m</c>, <c>q</c> texts, <c>n</c>, <c>r</c> whole numbers, <c>a</c>, <c>b</c> objects, <c>rows</c> objects in a row,
/// three deep. <c>z</c> is a name no file says.</para></summary>
public class SchemaRuleOverRandomTests : SchemaFixture
{
    private const int Seed = 20261226;
    private static readonly string[] Texts = ["k", "m", "q"];
    private static readonly string[] Numbers = ["n", "r"];
    private static readonly string[] Objects = ["a", "b"];

    // ── the files ──

    private sealed class Files(System.Random random, bool hasAnyOf)
    {
        // a top that says no field of its own, only its parts do, is where a name is easiest lost
        public JsonObject Top()
        {
            if (!Chance(35)) return Object(1, true);
            var file = new JsonObject { ["type"] = "object", ["if"] = Asks(1), ["then"] = Object(2, false) };
            if (hasAnyOf && Chance(30)) file["anyOf"] = new JsonArray(Object(2, false), new JsonObject());
            return file;
        }

        private bool Chance(int percent) => random.Next(100) < percent;

        private string One(string[] names) => names[random.Next(names.Length)];

        private JsonObject Object(int depth, bool isTyped)
        {
            var schema = new JsonObject();
            if (isTyped) schema["type"] = "object";
            var fields = new JsonObject();
            // a text too long for one says a part was tried and didn't fit
            foreach (var name in Texts)
                if (Chance(30)) fields[name] = Chance(15) ? new JsonObject { ["type"] = "string", ["maxLength"] = 2 }
                    : new JsonObject { ["type"] = "string" };
            foreach (var name in Numbers) if (Chance(25)) fields[name] = new JsonObject { ["type"] = "integer" };
            if (depth < 3)
            {
                foreach (var name in Objects) if (Chance(25)) fields[name] = Object(depth + 1, true);
                if (Chance(20)) fields["rows"] = new JsonObject { ["type"] = "array", ["items"] = Object(depth + 1, true) };
            }
            if (fields.Count > 0) schema["properties"] = fields;
            // only of a field said right here: a `required` naming none is an error in the file
            if (fields.Count > 0 && Chance(6)) schema["required"] = new JsonArray(fields.ElementAt(random.Next(fields.Count)).Key);
            if (isTyped && fields.Count > 0 && Chance(3)) schema["additionalProperties"] = false;

            if (depth < 3 && Chance(35))
            {
                schema["if"] = Asks(depth);
                schema["then"] = Object(depth + 1, false);
                if (Chance(40)) schema["else"] = Object(depth + 1, false);
            }
            if (Chance(15)) schema["not"] = Asks(depth);
            if (depth < 3 && Chance(15)) schema["allOf"] = new JsonArray(Object(depth + 1, false));
            if (hasAnyOf && depth < 3 && Chance(20))
                schema["anyOf"] = new JsonArray(Object(depth + 1, false), Chance(40) ? new JsonObject() : Object(depth + 1, false));
            return schema;
        }

        // a question about one text, here or one object further in; a number asked `7` of is never so
        private JsonObject Asks(int depth)
        {
            var name = One(Texts);
            var asked = new JsonObject
            {
                ["properties"] = new JsonObject { [name] = new JsonObject { ["const"] = random.Next(1, 3).ToString() } },
                ["required"] = new JsonArray(name)
            };
            if (depth >= 2 || !Chance(25)) return asked;
            var inside = One(Objects);
            return new JsonObject
            {
                ["properties"] = new JsonObject { [inside] = asked },
                ["required"] = new JsonArray(inside)
            };
        }
    }

    // ── the values ──

    private static JsonObject Value(System.Random random, int depth)
    {
        var value = new JsonObject();
        foreach (var name in Texts)
            if (random.Next(100) < 40) value[name] = random.Next(100) < 8 ? "long" : random.Next(1, 3).ToString();
        // now and then of the wrong type
        foreach (var name in Numbers)
            if (random.Next(100) < 30) value[name] = random.Next(100) < 8 ? JsonValue.Create("x") : JsonValue.Create(random.Next(1, 4));
        if (random.Next(100) < 10) value["z"] = "z";
        if (depth >= 3) return value;
        foreach (var name in Objects) if (random.Next(100) < 35) value[name] = Value(random, depth + 1);
        if (random.Next(100) < 25)
            value["rows"] = new JsonArray(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (JsonNode)Value(random, depth + 1)).ToArray());
        return value;
    }

    private static JsonNode Field(System.Random random, string name)
        => Texts.Contains(name) ? JsonValue.Create(random.Next(1, 3).ToString())!
            : Numbers.Contains(name) ? JsonValue.Create(random.Next(1, 4))!
            : Objects.Contains(name) ? Value(random, 2)
            : new JsonArray(Enumerable.Range(0, random.Next(1, 3)).Select(_ => (JsonNode)Value(random, 2)).ToArray());

    // ── what a value holds ──

    private Item Sends(JsonNode value)
        => (Item)Ctx.Json.Parse(System.Text.Json.JsonDocument.Parse(value.ToJsonString()).RootElement.Clone())!;

    // every name in order, each leaf with its type: two values that write the same are the same
    private string Written(Item item) => item switch
    {
        Dict dict => "{" + string.Join(",", dict.Entries(Ctx).OrderBy(entry => entry.Name, System.StringComparer.Ordinal)
            .Select(entry => $"{entry.Name}:{Written(entry.Peek())}")) + "}",
        Rows rows => "[" + string.Join(",", rows.Items(Ctx).Select(row => Written(row.Peek()))) + "]",
        _ => $"{item.Type.Name} {item}"
    };

    // each place that holds something
    private IEnumerable<string> Places(Item item, string place)
    {
        var at = 0;
        var inside = item switch
        {
            Dict dict => dict.Entries(Ctx).Select(entry => ($"{place}.{entry.Name}", entry.Peek())),
            Rows rows => rows.Items(Ctx).Select(row => ($"{place}[{at++}]", row.Peek())),
            _ => Enumerable.Empty<(string, Item)>()
        };
        return inside.Where(one => !one.Item2.IsNull).SelectMany(one => Places(one.Item2, one.Item1).Prepend(one.Item1));
    }

    // %name%, or its field
    private async Task<Item?> Holds(string name, string? field = null)
    {
        var item = await (await Read(name)).Value();
        if (field == null) return item as Item;
        return item is Dict dict ? dict.Entries(Ctx).FirstOrDefault(entry => entry.Name == field)?.Peek() : null;
    }

    private static string Seen(int seed, JsonObject file, JsonNode value, string what)
        => $"\nseed {seed}: {what}\n  file  {file.ToJsonString()}\n  value {value.ToJsonString()}";

    // ── 12z: made again of what was made, a value is the same ──

    private async Task MadeAgain(int files, int values)
    {
        var wrong = new List<string>();
        var made = 0;
        for (var number = 0; number < files; number++)
        {
            var seed = Seed + number;
            var random = new System.Random(seed);
            var file = new Files(random, hasAnyOf: false).Top();
            var name = $"f{number}.schema.json";
            File(name, file.ToJsonString());
            var make = await Goal($"Make{number}", $"variable.set(Name=%form%, Value=%request%, Type=\"{name}\")");
            var again = await Goal($"Again{number}", $"variable.set(Name=%again%, Value=%form%, Type=\"{name}\")");
            for (var at = 0; at < values && wrong.Count < 3; at++)
            {
                var value = Value(random, 1);
                await Ctx.Variable.Set("request", Sends(value));
                var first = await make.Start(Ctx);
                if (!first.Success)
                {
                    if (first.Error!.Key != "ValidationError") wrong.Add(Seen(seed, file, value, $"{first.Error.Key}: {first.Error.Message}"));
                    continue;
                }
                made++;
                var held = Written((await Holds("form"))!);
                var second = await again.Start(Ctx);
                if (!second.Success) wrong.Add(Seen(seed, file, value, $"made {held}, refused of that: {second.Error!.Message}"));
                else if (Written((await Holds("again"))!) is var twice && twice != held)
                    wrong.Add(Seen(seed, file, value, $"made {held}, of that {twice}"));
            }
        }
        await Assert.That(string.Join("", wrong)).IsEqualTo("");
        // files that refuse everything would say nothing
        await Assert.That(made).IsGreaterThan(files * values / 4);
    }

    [Test]
    public Task S212z_MadeAgainOfWhatWasMade_AValueIsTheSame() => MadeAgain(files: 150, values: 8);

    [Test, Explicit]
    public Task S212z_MadeAgain_Long() => MadeAgain(files: 4000, values: 20);

    // ── 8o: `set %form.x% = v` beside `as` of the whole with v in it ──

    private async Task WriteBesideAs(int files, int values)
    {
        var wrong = new List<string>();
        var held = 0;
        for (var number = 0; number < files; number++)
        {
            var seed = Seed + number;
            var random = new System.Random(seed);
            var file = new Files(random, hasAnyOf: true).Top();
            var name = $"f{number}.schema.json";
            File(name, file.ToJsonString());
            var make = await Goal($"Make{number}", $"variable.set(Name=%form%, Value=%request%, Type=\"{name}\")");
            var whole = await Goal($"Whole{number}", $"variable.set(Name=%whole%, Value=%request%, Type=\"{name}\")");
            var writes = new Dictionary<string, global::app.goal.@this>();
            for (var at = 0; at < values && wrong.Count < 3; at++)
            {
                var value = Value(random, 1);
                string[] names = [.. Texts, .. Numbers, .. Objects, "rows"];
                // half of the writes are of an object or the rows: there is something inside to lose
                var x = random.Next(2) == 0 ? (string[])["a", "b", "rows"] is var inner ? inner[random.Next(inner.Length)] : ""
                    : names[random.Next(names.Length)];
                var v = Field(random, x);
                var with = (JsonObject)value.DeepClone();
                with[x] = v.DeepClone();

                // what `as` answers of the whole with v in it
                await Ctx.Variable.Set("request", Sends(with));
                var taken = await whole.Start(Ctx);
                var kept = taken.Success ? await Holds("whole", x) : null;
                var keeps = kept == null ? [] : Places(kept, x).Prepend(x).ToHashSet(System.StringComparer.OrdinalIgnoreCase);
                var sent = Places(Sends(v is JsonObject or JsonArray ? v : new JsonObject { ["v"] = v.DeepClone() }), x)
                    .Where(place => v is JsonObject or JsonArray).Prepend(x).ToList();

                await Ctx.Variable.Set("request", Sends(value));
                if (!(await make.Start(Ctx)).Success) continue;
                if (!writes.TryGetValue(x, out var write))
                    write = writes[x] = await Goal($"Write{number}_{x}", $"variable.set(Name=%form.{x}%, Value=%v%)");
                await Ctx.Variable.Set("v", v is JsonObject or JsonArray ? Sends(v) : v.ToString() is var leaf && Numbers.Contains(x)
                    ? (object)long.Parse(leaf) : v.ToString());
                var wrote = await write.Start(Ctx);
                var after = wrote.Success ? await Holds("form", x) : null;
                var has = after == null ? [] : Places(after, x).Prepend(x).ToHashSet(System.StringComparer.OrdinalIgnoreCase);
                var what = $"set %form.{x}% = {v.ToJsonString()}";

                if (taken.Success && sent.All(keeps.Contains))
                {
                    held++;
                    if (!wrote.Success)
                        wrong.Add(Seen(seed, file, value, $"{what}: `as` keeps all of it, the write is refused: {wrote.Error!.Message}"));
                    else if (Written(after!) != Written(kept!))
                        wrong.Add(Seen(seed, file, value, $"{what}: `as` keeps {Written(kept!)}, the write {(after == null ? "nothing" : Written(after))}"));
                }
                else if (wrote.Success)
                {
                    if (!keeps.All(has.Contains))
                        wrong.Add(Seen(seed, file, value, $"{what}: `as` keeps {Written(kept!)}, the write only {(after == null ? "nothing" : Written(after))}"));
                }
                else if (!wrote.Error!.Message.Contains(x))
                    wrong.Add(Seen(seed, file, value, $"{what}: refused, naming no place: {wrote.Error.Key}: {wrote.Error.Message}"));
            }
        }
        await Assert.That(string.Join("", wrong)).IsEqualTo("");
        await Assert.That(held).IsGreaterThan(files * values / 8);
    }

    [Test]
    public Task S308o_AWrite_KeepsWhatAsWouldKeepOfTheWholeWithItIn() => WriteBesideAs(files: 150, values: 8);

    [Test, Explicit]
    public Task S308o_WriteBesideAs_Long() => WriteBesideAs(files: 4000, values: 20);
}
