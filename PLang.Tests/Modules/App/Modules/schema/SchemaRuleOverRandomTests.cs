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
    // the long runs ask other files than the ordinary ones
    private const int LongSeed = 70000000;
    private static readonly string[] Texts = ["k", "m", "q"];
    private static readonly string[] Numbers = ["n", "r"];
    private static readonly string[] Objects = ["a", "b"];

    // ── the files ──

    private sealed class Files(System.Random random, bool hasAnyOf)
    {
        // a top that says no field of its own, only its parts do, is where a name is easiest lost
        public JsonObject Top()
        {
            if (Chance(10)) return Reaching();
            if (Chance(10)) return Unsaid();
            // the file says an object itself, and a part says only a condition of it
            if (Chance(25))
            {
                var both = Object(1, true);
                var name = One(Objects);
                var fields = both["properties"] as JsonObject;
                if (fields == null) both["properties"] = fields = new JsonObject();
                if (fields[name] == null)
                    fields[name] = new JsonObject { ["type"] = "object", ["properties"] = new JsonObject { ["r"] = new JsonObject { ["type"] = "integer" } } };
                both["if"] = Asks(1);
                both["then"] = new JsonObject { ["properties"] = new JsonObject { [name] = Bare(1) } };
                both.Remove("else");
                return both;
            }
            if (!Chance(35)) return Object(1, true);
            var file = new JsonObject { ["type"] = "object", ["if"] = Asks(1), ["then"] = Object(2, false) };
            if (hasAnyOf && Chance(30)) file["anyOf"] = new JsonArray(Object(2, false), new JsonObject());
            return file;
        }

        // an object that says no fields, given some by a `then` further in, inside what the file's own `then` speaks of (140)
        private JsonObject Reaching()
        {
            var (outer, inner) = (One(Objects), One(Objects));
            JsonObject Says(string name) => new() { ["properties"] = new JsonObject { [name] = Object(3, false) } };
            var middle = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject { [inner] = new JsonObject { ["type"] = "object" } },
                ["if"] = Asks(2),
                ["then"] = Says(inner)
            };
            return new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject { [outer] = middle },
                ["if"] = Asks(1),
                ["then"] = Says(outer)
            };
        }

        // an object with a field that is any object, and an `else` that says more of both, beside a `then` that says
        // nothing: when the `then` applies, what the `else` names is said by no part that does (145)
        private JsonObject Unsaid()
        {
            var (outer, inner) = (One(Objects), One(Objects));
            var said = new JsonObject
            {
                ["properties"] = new JsonObject
                {
                    ["r"] = new JsonObject { ["type"] = "integer" },
                    [inner] = Object(3, false)
                }
            };
            return new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["k"] = new JsonObject { ["type"] = "string" },
                    [outer] = new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject { [inner] = new JsonObject { ["type"] = "object" } }
                    }
                },
                ["if"] = Asks(2),
                ["then"] = new JsonObject(),
                ["else"] = new JsonObject { ["properties"] = new JsonObject { [outer] = said } }
            };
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
            // a part's object that says only a condition: what the condition names is said nowhere else
            if (!isTyped && depth < 3 && Chance(30)) fields[One(Objects)] = Bare(depth);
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

        // an object that says only a condition: a `not`, or an `if` with its `then`
        private JsonObject Bare(int depth)
        {
            var bare = new JsonObject { ["type"] = "object" };
            if (Chance(50)) bare["not"] = Asks(depth + 1);
            else
            {
                bare["if"] = Asks(depth + 1);
                bare["then"] = Object(depth + 2, false);
            }
            return bare;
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

    // ── row 44 (180): a word that holds a schema may name its own file, or one that names it back ──

    private void NamesItself(JsonObject file, System.Random random, string name)
    {
        // a place in the file (`#/…`) has no other file to name it back
        var back = name.StartsWith('#') ? name : "back_" + name;
        if (back != name) File(back, random.Next(2) == 0 ? new JsonObject { ["$ref"] = name }.ToJsonString()
            : new JsonObject { ["type"] = "object", ["properties"] = new JsonObject { [Objects[0]] = new JsonObject { ["$ref"] = name } } }.ToJsonString());

        JsonObject Named() => new() { ["$ref"] = random.Next(2) == 0 ? name : back };

        void Walk(JsonObject node)
        {
            foreach (var word in (string[])["if", "then", "else", "not", "items"])
                if (node[word] is JsonObject held)
                {
                    if (random.Next(100) < 15) { node[word] = Named(); continue; }
                    Walk(held);
                    // the question asks about an object further in, of the file's own type (180)
                    if (word is "if" or "not" && random.Next(100) < 50)
                    {
                        if (held["properties"] is not JsonObject asked) held["properties"] = asked = new JsonObject();
                        asked[Objects[random.Next(Objects.Length)]] = Named();
                    }
                }
            if (node["properties"] is JsonObject fields)
                foreach (var field in fields.Select(one => one.Key).ToList())
                {
                    if (fields[field] is not JsonObject held) continue;
                    if (random.Next(100) < 10) fields[field] = Named(); else Walk(held);
                }
            foreach (var word in (string[])["allOf", "anyOf"])
                if (node[word] is JsonArray parts)
                    for (var at = 0; at < parts.Count; at++)
                    {
                        if (parts[at] is not JsonObject held) continue;
                        if (random.Next(100) < 15) parts[at] = Named(); else Walk(held);
                    }
        }

        Walk(file);
        if (random.Next(100) < 50) AsksInsideItsOwn(file, random, name);
    }

    // security's shape: a field, or a field's rows, that is the file's own type, and an `if` that asks inside it and
    // names no type. It asks something of its own, so it can't drop out as one that only names the type does
    private void AsksInsideItsOwn(JsonObject file, System.Random random, string name)
    {
        if (file["properties"] is not JsonObject fields) file["properties"] = fields = new JsonObject();
        var (text, needed) = (Texts[random.Next(Texts.Length)], Texts[random.Next(Texts.Length)]);
        var asked = new JsonObject { ["properties"] = new JsonObject { [text] = new JsonObject { ["const"] = random.Next(1, 3).ToString() } } };
        var own = new JsonObject { ["$ref"] = name };
        var at = random.Next(2) == 0 ? "rows" : Objects[random.Next(Objects.Length)];
        fields[at] = at == "rows" ? new JsonObject { ["type"] = "array", ["items"] = own } : own;
        fields[needed] ??= new JsonObject { ["type"] = "string" };
        // or, as security's file, the question names the type the field already is
        if (random.Next(2) == 0) asked = new JsonObject { ["$ref"] = name };
        file["if"] = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject { [at] = at == "rows" ? new JsonObject { ["type"] = "array", ["items"] = asked } : asked }
        };
        file["then"] = random.Next(2) == 0 ? new JsonObject { ["required"] = new JsonArray(needed) } : new JsonObject();
        file.Remove("else");
    }

    // a value with a chain of objects and rows 1 to 20 deep in it
    private static JsonObject Deep(System.Random random)
    {
        var top = Value(random, 1);
        var at = top;
        for (var levels = random.Next(1, 21); levels > 0; levels--)
        {
            var next = Value(random, 3);
            if (random.Next(4) == 0) at["rows"] = new JsonArray(next);
            else at[Objects[random.Next(Objects.Length)]] = next;
            at = next;
        }
        return top;
    }

    // a stack overflow takes its process with it: these run in one apart from the other tests
    private static readonly Together NamingItself = new(typeof(SchemaRuleOverRandomTests), 1L << 31,
        nameof(S544_MadeAgain_Inside), nameof(S544_Write_Inside), nameof(S546_Said_Inside));

    [Test, Explicit]
    public Task S544_MadeAgain_Inside() => MadeAgain(files: 60, values: 4, namesItself: true);

    [Test]
    public Task S544_FilesThatNameThemselves_MadeAgainOfWhatWasMade_AValueIsTheSame()
        => NamingItself.Passed(nameof(S544_MadeAgain_Inside));

    [Test, Explicit]
    public Task S544_Write_Inside() => WriteBesideAs(files: 60, values: 4, namesItself: true);

    [Test]
    public Task S544_FilesThatNameThemselves_AWriteKeepsWhatAsWouldKeep()
        => NamingItself.Passed(nameof(S544_Write_Inside));

    // ── row 46 (185): what a file says is the same after its values were checked ──

    private async Task SaidAfter(int files, int values, bool namesItself)
    {
        var wrong = new List<string>();
        var (checks, refused) = (0, 0);
        for (var number = 0; number < files && wrong.Count < 3; number++)
        {
            var seed = Seed + number;
            var random = new System.Random(seed);
            var file = new Files(random, hasAnyOf: true).Top();
            var name = $"f{number}.schema.json";
            // as security's: the node stands under `$defs` and names itself there, and the file has a field of it
            if (namesItself)
            {
                NamesItself(file, random, "#/$defs/a");
                file = new JsonObject
                {
                    ["$defs"] = new JsonObject { ["a"] = file }, ["type"] = "object",
                    ["properties"] = new JsonObject { ["f"] = new JsonObject { ["$ref"] = "#/$defs/a" } }
                };
            }
            var isTwoDeep = !namesItself && number % 2 == 0;
            if (isTwoDeep) AsksTwoDeep(file);
            File(name, file.ToJsonString());
            // only a file that names itself may be one plang refuses
            if (namesItself && await IsRefused(name)) { refused++; continue; }
            var type = await App.type.list.schema.Load(name, Ctx);
            var before = SchemaSharedTests.Said(type);
            for (var at = 0; at < values; at++)
            {
                var value = namesItself ? Deep(random) : Value(random, 1);
                if (namesItself) value = new JsonObject { ["f"] = value };
                // the walk gets to the second `if` only through both fields
                if (isTwoDeep)
                {
                    var outer = value[Objects[0]] as JsonObject ?? new JsonObject();
                    if (outer[Objects[1]] is not JsonObject) outer[Objects[1]] = new JsonObject();
                    value[Objects[0]] = outer;
                }
                // a check that throws is still looked after: what it wrote before is what is asked about
                try
                {
                    var result = await type.Create(Sends(value), Ctx);
                    if (!result.Success && result.Error!.Key != "ValidationError")
                        wrong.Add(Seen(seed, file, value, $"{result.Error.Key}: {result.Error.Message}"));
                }
                catch (System.Exception ex) { wrong.Add(Seen(seed, file, value, $"{ex.GetType().Name}: {ex.Message}")); }
                checks++;
                var after = SchemaSharedTests.Said(type);
                if (after == before) continue;
                wrong.Add(Seen(seed, file, value, $"the file said\n  {before}\n  and says\n  {after}"));
                break;
            }
        }
        await Assert.That(string.Join("", wrong)).IsEqualTo("");
        await Checked(refused, files);
        await Assert.That(checks).IsGreaterThan(files * values / 2);
    }

    // an `if` that asks inside a field whose own type has an `if` that asks inside one of its fields, each naming
    // what that type lacks: what the outer one makes of the field's type hasn't been asked its own `if` yet
    private static void AsksTwoDeep(JsonObject file)
    {
        static JsonObject Object(string name, JsonObject field)
            => new() { ["type"] = "object", ["properties"] = new JsonObject { [name] = field } };
        static void Asks(JsonObject type, string field, string lacking)
        {
            type["if"] = new JsonObject { ["properties"] = new JsonObject
                { [field] = Object(lacking, new JsonObject { ["type"] = "string" }) } };
            type["then"] = new JsonObject();
            type.Remove("else");
        }

        var inner = Object("k", new JsonObject { ["type"] = "string" });
        var middle = Object(Objects[1], inner);
        Asks(middle, Objects[1], "lackedInner");
        if (file["properties"] is not JsonObject fields) file["properties"] = fields = new JsonObject();
        fields[Objects[0]] = middle;
        Asks(file, Objects[0], "lackedMiddle");
    }

    private async Task<bool> IsRefused(string name)
    {
        try { await App.type.list.schema.Load(name, Ctx); return false; }
        catch (global::app.error.AppException) { return true; }
    }

    // how many files were refused as files, said; a run that mostly checks nothing is red
    private static async Task Checked(int refused, int files)
    {
        Console.WriteLine($"refused as files: {refused} of {files}");
        await Assert.That(refused).IsLessThan(files / 2).Because($"{refused} of {files} files were refused, so the run checks little");
    }

    [Test]
    public Task S546_OverRandomFiles_WhatAFileSays_IsTheSameAfterItsValuesWereChecked() => SaidAfter(files: 150, values: 8, namesItself: false);

    [Test, Explicit]
    public Task S546_Said_Inside() => SaidAfter(files: 60, values: 4, namesItself: true);

    [Test]
    public Task S546_OverFilesThatNameThemselves_WhatAFileSays_IsTheSame()
        => NamingItself.Passed(nameof(S546_Said_Inside));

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
        // at the top most values hold their objects: there is something for a part to say of
        foreach (var name in Objects) if (random.Next(100) < (depth == 1 ? 65 : 35)) value[name] = Value(random, depth + 1);
        if (random.Next(100) < 25)
            value["rows"] = new JsonArray(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (JsonNode)Value(random, depth + 1)).ToArray());
        return value;
    }

    private static JsonNode Field(System.Random random, string name)
        => Texts.Contains(name) ? JsonValue.Create(random.Next(1, 3).ToString())!
            : Numbers.Contains(name) ? JsonValue.Create(random.Next(1, 4))!
            : Objects.Contains(name) ? Value(random, 2)
            : new JsonArray(Enumerable.Range(0, random.Next(1, 3)).Select(_ => (JsonNode)Value(random, 2)).ToArray());

    // the file or the value refused for what it is: any other error is plang broken (140)
    private static bool Refusal(global::app.data.@this result) => result.Error!.Key is "ValidationError" or "SchemaInvalid";

    // ── what a value holds ──

    private Item Sends(JsonNode value)
        => (Item)Ctx.Json.Parse(System.Text.Json.JsonDocument.Parse(value.ToJsonString()).RootElement.Clone())!;

    // a held value as the json that would send it
    private JsonNode Json(Item item) => item switch
    {
        Dict dict => new JsonObject(dict.Entries(Ctx).Select(entry => KeyValuePair.Create(entry.Name, (JsonNode?)Json(entry.Peek())))),
        Rows rows => new JsonArray([.. rows.Items(Ctx).Select(row => (JsonNode?)Json(row.Peek()))]),
        _ when item.Type.Name == "number" => JsonValue.Create(long.Parse(item.ToString()!)),
        _ when item.Type.Name == "text" => JsonValue.Create(item.ToString()!),
        _ => throw new System.InvalidOperationException($"the generator makes no {item.Type.Name}")
    };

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

    // ── what a file names, read from its json here and never from plang's answer (113) ──

    // each place any part of `schema` names, a condition's too, whether the part applies or not: `.a.q`, `.rows[].k`
    private static IEnumerable<string> Named(JsonNode? schema, string place)
    {
        if (schema is not JsonObject node) yield break;
        if (node["properties"] is JsonObject fields)
            foreach (var (name, field) in fields)
            {
                yield return $"{place}.{name}";
                foreach (var inside in Named(field, $"{place}.{name}")) yield return inside;
            }
        foreach (var inside in Named(node["items"], place + "[]")) yield return inside;
        foreach (var word in (string[])["if", "then", "else", "not"])
            foreach (var inside in Named(node[word], place)) yield return inside;
        foreach (var word in (string[])["allOf", "anyOf"])
            foreach (var part in node[word] as JsonArray ?? [])
                foreach (var inside in Named(part, place)) yield return inside;
    }

    // each name sent in `value` that an `if` or a `not` asked of it names: asked by the file, or by a part that applies
    // to the value. No `anyOf` here.
    private static IEnumerable<string> Asked(JsonNode? schema, JsonNode? value, string place)
    {
        if (schema is not JsonObject node) yield break;
        if (value is JsonArray rows)
        {
            for (var at = 0; at < rows.Count; at++)
                foreach (var one in Asked(node["items"], rows[at], $"{place}[{at}]")) yield return one;
            yield break;
        }
        if (value is not JsonObject sent) yield break;
        foreach (var word in (string[])["if", "not"])
            foreach (var one in Names(node[word], sent, place)) yield return one;
        if (node["properties"] is JsonObject fields)
            foreach (var (name, field) in fields)
                foreach (var one in Asked(field, sent[name], $"{place}.{name}")) yield return one;
        foreach (var part in node["allOf"] as JsonArray ?? [])
            foreach (var one in Asked(part, sent, place)) yield return one;
        if (node["if"] is { } question)
            foreach (var one in Asked(node[Holds(question, sent) ? "then" : "else"], sent, place)) yield return one;
    }

    // the names a condition names that were sent
    private static IEnumerable<string> Names(JsonNode? condition, JsonObject sent, string place)
    {
        if (condition?["properties"] is not JsonObject asked) yield break;
        foreach (var (name, inside) in asked)
        {
            if (sent[name] is not { } value) continue;
            yield return $"{place}.{name}";
            if (value is JsonObject further)
                foreach (var one in Names(inside, further, $"{place}.{name}")) yield return one;
        }
    }

    // whether a condition of these files holds: what it requires is there, and each name that is there is what it asks
    private static bool Holds(JsonNode condition, JsonObject sent)
    {
        if ((condition["required"] as JsonArray ?? []).Any(name => sent[name!.GetValue<string>()] == null)) return false;
        foreach (var (name, asked) in condition["properties"] as JsonObject ?? [])
        {
            if (sent[name] is not { } value) continue;
            if (asked!["const"] is { } expected
                ? value is not JsonValue leaf || leaf.ToJsonString() != expected.ToJsonString()
                : value is not JsonObject further || !Holds(asked, further)) return false;
        }
        return true;
    }

    // ── 12z: made again of what was made, a value is the same. 12aa (113): and what was made has each name sent that a
    // condition asked of it names ──

    private async Task MadeAgain(int files, int values, bool asksNames = false, int from = Seed, bool namesItself = false)
    {
        var wrong = new List<string>();
        var made = 0;
        var asked = 0;
        // the losses of names, one example of each shape, so one cause can't hide another
        var shapes = new HashSet<string>();
        var losing = 0;
        var refused = 0;
        for (var number = 0; number < files; number++)
        {
            var seed = from + number;
            var random = new System.Random(seed);
            var file = new Files(random, hasAnyOf: false).Top();
            var name = $"f{number}.schema.json";
            if (namesItself) NamesItself(file, random, name);
            File(name, file.ToJsonString());
            if (namesItself && await IsRefused(name)) { refused++; continue; }
            var make = await Goal($"Make{number}", $"variable.set(Name=%form%, Value=%request%, Type=\"{name}\")");
            var again = await Goal($"Again{number}", $"variable.set(Name=%again%, Value=%form%, Type=\"{name}\")");
            for (var at = 0; at < values && (asksNames || wrong.Count < 3); at++)
            {
                var value = namesItself ? Deep(random) : Value(random, 1);
                await Ctx.Variable.Set("request", Sends(value));
                var first = await make.Start(Ctx);
                if (!first.Success)
                {
                    if (first.Error!.Key != "ValidationError") wrong.Add(Seen(seed, file, value, $"{first.Error.Key}: {first.Error.Message}"));
                    continue;
                }
                made++;
                if (asksNames)
                {
                    var names = Asked(file, value, "").Distinct().ToList();
                    var has = Places((await Holds("form"))!, "").ToHashSet(System.StringComparer.OrdinalIgnoreCase);
                    asked += names.Count;
                    var lost = names.Where(place => !has.Contains(place)).ToList();
                    if (lost.Count > 0)
                    {
                        losing++;
                        var closed = file["additionalProperties"] is null ? "open" : "closed";
                        if (shapes.Add($"{closed} {string.Join(", ", lost)}") && wrong.Count < 12)
                            wrong.Add(Seen(seed, file, value, $"made {Written((await Holds("form"))!)}, without {string.Join(", ", lost)}"));
                    }
                    continue;
                }
                var held = Written((await Holds("form"))!);
                var second = await again.Start(Ctx);
                if (!second.Success) wrong.Add(Seen(seed, file, value, $"made {held}, refused of that: {second.Error!.Message}"));
                else if (Written((await Holds("again"))!) is var twice && twice != held)
                    wrong.Add(Seen(seed, file, value, $"made {held}, of that {twice}"));
            }
        }
        if (losing > 0) wrong.Insert(0, $"{losing} values lost a name, in {shapes.Count} shapes");
        await Assert.That(string.Join("", wrong)).IsEqualTo("");
        // files that refuse everything would say nothing
        if (namesItself) await Checked(refused, files);
        await Assert.That(made).IsGreaterThan(namesItself ? 0 : files * values / 4);
        if (asksNames) await Assert.That(asked).IsGreaterThan(files);
    }

    [Test]
    public Task S212z_MadeAgainOfWhatWasMade_AValueIsTheSame() => MadeAgain(files: 150, values: 8);

    [Test, Explicit]
    public Task S212z_MadeAgain_Long() => MadeAgain(files: 4000, values: 20, from: LongSeed);

    [Test]
    public Task S212aa_WhatIsMade_HasEachNameSentThatAConditionAskedOfItNames() => MadeAgain(files: 150, values: 8, asksNames: true);

    [Test, Explicit]
    public Task S212aa_Asked_Long() => MadeAgain(files: 4000, values: 20, asksNames: true, from: LongSeed);

    // ── 31 (143): each type a value may have is written, read and opened, and is the same type with the same fields ──

    // what %name% answers of itself: its type, and of each name a file may say: a type, a value, empty, or a stop
    private async Task<string> Answers(string name)
    {
        var answers = new List<string> { await Type(name) };
        if (await (await Read(name)).Value() is Dict)
            foreach (var field in Texts.Concat(Numbers).Concat(Objects).Append("rows").Append("z").Append("nope"))
            {
                var read = await Read($"{name}.{field}");
                var value = read.Success ? await read.Value() : null;
                // a read answers a name that isn't there as it does an empty one: only a step that uses it stops
                var stops = !read.Success || value is null or { IsNull: true }
                    && !(await Run($"variable.set(Name=%read%, Value=\"<%{name}.{field}%>\")")).Success;
                answers.Add($"{field}: " + (stops ? "stops" : value is null or { IsNull: true } ? "empty"
                    : value is Dict or Rows ? await Type($"{name}.{field}") : $"{await Type($"{name}.{field}")} {value}"));
            }
        return string.Join(", ", answers);
    }

    // %form% and each object and list in it, each also held by itself, answer after a snapshot what they answered before:
    // by itself, a value's type is written as its own address
    // null when the value is rightly refused, and none was made
    private async Task<string?> Kept31(string file, JsonNode value)
    {
        await Succeeds($"variable.set(Name=%request%, Value=0)");
        await Ctx.Variable.Set("request", Sends(value));
        var made = await Run($"variable.set(Name=%form%, Value=%request%, Type=\"{file}\")");
        if (!made.Success) return Refusal(made) ? null :$"made: {made.Error!.Key}: {made.Error.Message}";

        var names = new List<string> { "form" };
        var places = new List<string> { "" };
        foreach (var place in Places((await Holds("form"))!, "").ToList())
            if (await (await Read("form" + place)).Value() is Dict or Rows)
            {
                await Succeeds($"variable.set(Name=%v{names.Count}%, Value=%form{place}%)");
                names.Add($"v{names.Count}");
                places.Add(place);
            }
        var before = new List<string>();
        foreach (var name in names) before.Add(await Answers(name));
        // a kept whole is what the file says of what it holds, not of what was sent (154): `as` of the form, never kept
        var again = await Run($"variable.set(Name=%again%, Value=%form%, Type=\"{file}\")");
        if (!again.Success) return $"made again: {again.Error!.Key}: {again.Error.Message}";
        before[0] = await Answers("again");
        await Succeeds("variable.set(Name=%again%, Value=0)");

        var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
        Another();
        await App.Restore(await Ctx.Snapshot(text), Ctx);

        var wrong = "";
        for (var at = 0; at < names.Count; at++)
        {
            var after = await Answers(names[at]);
            // an object kept by itself is what its own place says: what only the whole around it said is gone (150)
            var was = at == 0 ? before[at] : System.Text.RegularExpressions.Regex.Replace(before[at], @"(\w+): empty", field =>
                after.Contains($"{field.Groups[1].Value}: stops") && !Says(JsonNode.Parse(Text31(file))!, places[at], field.Groups[1].Value)
                    ? $"{field.Groups[1].Value}: stops" : field.Value);
            if (after != was) wrong += $"\n  {names[at]} was {before[at]}\n  {names[at]} is  {after}";
        }
        return wrong;
    }

    private string Text31(string file) => System.IO.File.ReadAllText(At(file));

    // whether what stands at `place` of the file names `name` in any of its parts; a `$ref` on the way may, so it does
    private static bool Says(JsonNode schema, string place, string name)
    {
        var at = new List<JsonObject>();
        // on the way to the place, a `then`, an `else` or an option is the whole's and not the place's; `allOf` is both
        var isThere = false;
        void Parts(JsonNode? node)
        {
            if (node is not JsonObject one) return;
            at.Add(one);
            foreach (var word in isThere ? new[] { "allOf", "anyOf", "oneOf" } : ["allOf"])
                if (one[word] is JsonArray many) foreach (var each in many) Parts(each);
            if (isThere) foreach (var word in new[] { "if", "then", "else", "not" }) Parts(one[word]);
        }

        Parts(schema);
        foreach (System.Text.RegularExpressions.Match step in System.Text.RegularExpressions.Regex.Matches(place, @"\.(\w+)|\[\d+\]"))
        {
            if (at.Any(one => one["$ref"] != null)) return true;
            var next = at.Select(one => step.Groups[1].Success ? one["properties"]?[step.Groups[1].Value] : one["items"]).ToList();
            at.Clear();
            next.ForEach(Parts);
        }
        // at the place itself, any of its parts
        isThere = true;
        var here = at.ToList();
        at.Clear();
        here.ForEach(Parts);
        return at.Any(one => one["$ref"] != null || one["properties"]?[name] != null);
    }

    // the places a random file has none of: a field two parts of an `allOf` say and the file doesn't, and a place
    // through a `$ref`, in this file and in another
    [Test]
    public async Task S531_TheTypesOfAFieldPartsSay_AndOfAPlaceThroughARef_AreTheSameReadBack()
    {
        await AsOneTest();
        File("other.schema.json", """{ "type": "object", "properties": { "m": { "type": "string" }, "in": { "$ref": "#/$defs/deep" } }, "$defs": { "deep": { "type": "object", "properties": { "q": { "type": "string" } } } } }""");
        File("parts.schema.json", """
            { "type": "object",
              "properties": { "a": { "$ref": "#/$defs/here" }, "b": { "$ref": "other.schema.json" }, "rows": { "type": "array", "items": { "$ref": "other.schema.json" } } },
              "allOf": [
                { "properties": { "k": { "type": "string" }, "d": { "type": "object", "properties": { "n": { "type": "integer" } } } } },
                { "properties": { "d": { "type": "object", "properties": { "r": { "type": "integer" } } } } } ],
              "$defs": { "here": { "type": "object", "properties": { "n": { "type": "integer" }, "b": { "$ref": "#/$defs/here" } } } } }
            """);

        var wrong = await Kept31("parts.schema.json", JsonNode.Parse(
            """{ "a": { "n": 1, "b": { "n": 2 } }, "b": {}, "rows": [ {}, { "in": { "q": "1" } } ], "d": { "n": 1 } }""")!);

        await Assert.That(wrong).IsNotNull().Because("the value is made");
        await Assert.That(wrong).IsEqualTo("");
    }

    [Test]
    public async Task S531_OverRandomFiles_EachTypeAValueMayHave_IsTheSameReadBack()
    {
        await AsOneTest();
        var wrong = new List<string>();
        var kept = 0;
        // the first 25, and by their numbers two more that found a difference (154; its third is in the 25)
        foreach (var number in Enumerable.Range(0, 25).Append(50).Append(54))
        {
            if (wrong.Count >= 3) break;
            var seed = Seed + number;
            var random = new System.Random(seed);
            var file = new Files(random, hasAnyOf: true).Top();
            var name = $"f{number}.schema.json";
            File(name, file.ToJsonString());
            for (var at = 0; at < 3 && wrong.Count < 3; at++)
            {
                var value = Value(random, 1);
                var said = await Kept31(name, value);
                if (said == "") kept++;
                else if (said != null) wrong.Add(Seen(seed, file, value, said));
            }
        }
        await Assert.That(wrong.Count).IsEqualTo(0).Because(string.Concat(wrong));
        await Assert.That(kept).IsGreaterThan(27);
    }

    // ── 8o:`set %form.x% = v` beside `as` of the whole with v in it. 8p (113): and a write that is taken has each place
    // sent in v that any part of the file names there ──

    private async Task WriteBesideAs(int files, int values, bool asksNames = false, int from = Seed, bool namesItself = false)
    {
        var wrong = new List<string>();
        var held = 0;
        var named = 0;
        var refused = 0;
        // data refused is an answer; a file that names itself is loaded first, so here a refused file is never one
        bool Answers(global::app.data.@this result) => namesItself ? result.Error!.Key == "ValidationError" : Refusal(result);
        for (var number = 0; number < files; number++)
        {
            var seed = from + number;
            var random = new System.Random(seed);
            var file = new Files(random, hasAnyOf: true).Top();
            var name = $"f{number}.schema.json";
            if (namesItself) NamesItself(file, random, name);
            File(name, file.ToJsonString());
            if (namesItself && await IsRefused(name)) { refused++; continue; }
            var make = await Goal($"Make{number}", $"variable.set(Name=%form%, Value=%request%, Type=\"{name}\")");
            var whole = await Goal($"Whole{number}", $"variable.set(Name=%whole%, Value=%request%, Type=\"{name}\")");
            var writes = new Dictionary<string, global::app.goal.@this>();
            for (var at = 0; at < values && wrong.Count < 3; at++)
            {
                var value = namesItself ? Deep(random) : Value(random, 1);
                string[] names = [.. Texts, .. Numbers, .. Objects, "rows"];
                // half of the writes are of an object or the rows: there is something inside to lose
                var x = random.Next(2) == 0 ? (string[])["a", "b", "rows"] is var inner ? inner[random.Next(inner.Length)] : ""
                    : names[random.Next(names.Length)];
                var v = Field(random, x);
                await Ctx.Variable.Set("request", Sends(value));
                var first = await make.Start(Ctx);
                if (!first.Success)
                {
                    if (!Answers(first)) wrong.Add(Seen(seed, file, value, $"made: {first.Error!.Key}: {first.Error.Message}"));
                    continue;
                }

                // what `as` answers of the whole the program has, with v in it: what `form` holds, not what was sent
                // (a name the schema didn't keep is gone, and may have ruled a part out, 106, 139)
                var with = (JsonObject)Json((await Holds("form"))!);
                with[x] = v.DeepClone();
                await Ctx.Variable.Set("request", Sends(with));
                var taken = await whole.Start(Ctx);
                if (!taken.Success && !Answers(taken))
                    wrong.Add(Seen(seed, file, with, $"`as` of the whole: {taken.Error!.Key}: {taken.Error.Message}"));
                var kept = taken.Success ? await Holds("whole", x) : null;
                var keeps = kept == null ? [] : Places(kept, x).Prepend(x).ToHashSet(System.StringComparer.OrdinalIgnoreCase);
                var sent = Places(Sends(v is JsonObject or JsonArray ? v : new JsonObject { ["v"] = v.DeepClone() }), x)
                    .Where(place => v is JsonObject or JsonArray).Prepend(x).ToList();

                if (!writes.TryGetValue(x, out var write))
                    write = writes[x] = await Goal($"Write{number}_{x}", $"variable.set(Name=%form.{x}%, Value=%v%)");
                await Ctx.Variable.Set("v", v is JsonObject or JsonArray ? Sends(v) : v.ToString() is var leaf && Numbers.Contains(x)
                    ? (object)long.Parse(leaf) : v.ToString());
                var wrote = await write.Start(Ctx);
                // a write alone may also be refused for a name the value doesn't have; whether it should have it is asked below
                if (!wrote.Success && !Answers(wrote) && wrote.Error!.Key != "VariableNotFound")
                {
                    wrong.Add(Seen(seed, file, value, $"set %form.{x}% = {v.ToJsonString()}: {wrote.Error!.Key}: {wrote.Error.Message}"));
                    continue;
                }
                var after = wrote.Success ? await Holds("form", x) : null;
                var has = after == null ? [] : Places(after, x).Prepend(x).ToHashSet(System.StringComparer.OrdinalIgnoreCase);
                var what = $"set %form.{x}% = {v.ToJsonString()}";

                if (asksNames)
                {
                    if (!wrote.Success)
                    {
                        if (!wrote.Error!.Message.Contains(x))
                            wrong.Add(Seen(seed, file, value, $"{what}: refused, naming no place: {wrote.Error.Key}: {wrote.Error.Message}"));
                        continue;
                    }
                    var said = Named(file, "").ToHashSet(System.StringComparer.OrdinalIgnoreCase);
                    var theirs = sent.Where(place => said.Contains("." + System.Text.RegularExpressions.Regex.Replace(place, @"\[\d+\]", "[]"))).ToList();
                    named += theirs.Count;
                    var lost = theirs.Where(place => !has.Contains(place)).ToList();
                    if (lost.Count > 0)
                        wrong.Add(Seen(seed, file, value, $"{what}: taken, {(after == null ? "nothing" : Written(after))}, without {string.Join(", ", lost)}"));
                    continue;
                }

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
        if (namesItself) await Checked(refused, files);
        // files that say nothing of what is written would say nothing here
        await Assert.That(asksNames ? named : held).IsGreaterThan(namesItself ? 0 : files * values / 8);
    }

    [Test]
    public Task S308o_AWrite_KeepsWhatAsWouldKeepOfTheWholeWithItIn() => WriteBesideAs(files: 60, values: 8);

    [Test, Explicit]
    public Task S308o_WriteBesideAs_Long() => WriteBesideAs(files: 4000, values: 20, from: LongSeed);

    [Test]
    public Task S308p_AWriteThatIsTaken_HasEachPlaceSentThatAnyPartNames() => WriteBesideAs(files: 60, values: 8, asksNames: true);

    [Test, Explicit]
    public Task S308p_Named_Long() => WriteBesideAs(files: 4000, values: 20, asksNames: true, from: LongSeed);

    // ── 31 (143): the address of each type a value may have, written, read and opened, is that type ──

    // some of the objects in `schema` moved under `$defs`, or to a file of their own, and named there
    private void Refer(JsonNode? schema, JsonObject defs, System.Random random, string file)
    {
        if (schema is JsonArray each)
        {
            foreach (var one in each) Refer(one, defs, random, file);
            return;
        }
        if (schema is not JsonObject node) return;
        foreach (var (word, inside) in node.ToList())
        {
            if (word is "if" or "not" or "$defs") continue;
            Refer(inside, defs, random, file);
        }
        if (node["properties"] is not JsonObject fields) return;
        foreach (var name in Objects)
        {
            if (fields[name] is not JsonObject its || its["type"] == null || random.Next(100) >= 40) continue;
            var other = $"{file}_{defs.Count}_{random.Next(1000000)}";
            var text = its.ToJsonString();
            // one that names this file's own can't be read from another
            var isOther = random.Next(2) == 0 && !text.Contains("#/$defs/");
            if (isOther) File($"{other}.schema.json", text);
            else defs[other] = its.DeepClone();
            fields[name] = new JsonObject { ["$ref"] = isOther ? $"{other}.schema.json" : $"#/$defs/{other}" };
        }
    }

    // each name a value of `type` may have, whichever parts apply, all the way in; not one that only a condition asks
    // about, which is held as it was sent and is said by no type
    private string Says(global::app.type.@this type) => string.Join(" ", Names(type, "", 4).Distinct().Order(System.StringComparer.Ordinal));

    private IEnumerable<string> Names(global::app.type.@this type, string place, int deep)
    {
        if (type.Element is { } element) return Names(element, place + "[]", deep);
        if (type.Schema is not { } schema || deep == 0) return [];
        return schema.Side().Select(side => side.Schema).OfType<global::app.type.schema.@this>().Prepend(schema)
            .SelectMany(one => one.Property).Select(field => field.Name).Distinct()
            .Select(name => (Place: $"{place}.{name}", Type: schema.Of(name)!)).Where(one => !one.Type.Polymorphic || one.Type.Schema != null)
            .SelectMany(one => Names(one.Type, one.Place, deep - 1).Prepend(one.Place));
    }

    // where the schema of `type` stands, and by what it goes when that is another
    private static string At(global::app.type.@this type)
        => type.Schema is not { Place: { } place } schema ? "no place"
            : $"{place.File.Path.Name}#{place.Pointer}{(schema.By is { } by ? $" by {by.Pointer}" : "")}";

    // `type` as it is kept: written in the store's view, and read
    private async Task<global::app.type.@this> Kept(global::app.type.@this type)
    {
        using var bytes = new System.IO.MemoryStream();
        await using (var utf8 = new System.Text.Json.Utf8JsonWriter(bytes))
            await type.Output(new global::app.type.item.wire.kind.plang.Writer(utf8, global::app.View.Store, Ctx));
        return Again(bytes.ToArray());
    }

    private global::app.type.@this Again(byte[] raw)
    {
        var utf8 = new System.Text.Json.Utf8JsonReader(raw);
        utf8.Read();
        var reader = new global::app.type.item.kind.json.Reader(utf8, raw, global::app.View.Store, Ctx, null);
        return (global::app.type.@this)new global::app.type.serializer.Reader().Read(ref reader, null);
    }

    private async Task EachIsKept(int files, int values, bool hasAnyOf = false, int from = Seed)
    {
        var wrong = new List<string>();
        var kept = 0;
        for (var number = 0; number < files && wrong.Count < 3; number++)
        {
            var seed = from + number;
            var random = new System.Random(seed);
            var file = new Files(random, hasAnyOf).Top();
            var name = $"f{number}.schema.json";
            var defs = new JsonObject();
            Refer(file, defs, random, $"r{number}");
            if (defs.Count > 0) file["$defs"] = defs;
            File(name, file.ToJsonString());
            var make = await Goal($"Make{number}", $"variable.set(Name=%form%, Value=%request%, Type=\"{name}\")");
            for (var at = 0; at < values && wrong.Count < 3; at++)
            {
                var value = Value(random, 1);
                await Ctx.Variable.Set("request", Sends(value));
                if (!(await make.Start(Ctx)).Success) continue;
                // which option a kept value is comes from what it holds: a name that was left out may have ruled one out
                for (var again = 0; hasAnyOf && again < 2; again++)
                {
                    await Ctx.Variable.Set("request", Sends(Json((await Holds("form"))!)));
                    if (!(await make.Start(Ctx)).Success) break;
                }
                await Look((await Holds("form"))!, "", null);

                // each value in it, kept by itself; the whole is asked for the fields this very value has, too
                async Task Look(Item item, string place, Item? whole)
                {
                    if (item.Type.Schema != null)
                    {
                        kept++;
                        var type = item.Type;
                        try
                        {
                            var address = await Kept(type);
                            var opened = await App.type.list.schema.Open(address, Ctx);
                            var said = new global::app.type.@this(type.Family, type.kind.IsEmpty ? null : type.kind, false, null) { Schema = type.Schema.Said };
                            if (!hasAnyOf && Says(opened) != Says(said)) wrong.Add(Seen(seed, file, value, $"`{place}`, at {At(type)}, was\n  {Says(said)}\n  and is\n  {Says(opened)}"));
                            // what only an option says of it isn't at its place in the file
                            else if (!(hasAnyOf && opened.Schema == null) && !opened.Equals(type) || !address.Equals(type)) wrong.Add(Seen(seed, file, value, $"`{place}`, at {At(type)}, is another type, at {At(opened)}"));
                            var its = await new global::app.type.schema.make.@this(Ctx).Open(item.Retype(address));
                            if (whole == null && Says(its) != Says(type))
                                wrong.Add(Seen(seed, file, value, $"`{place}`, the value, was\n  {Says(type)}\n  and is\n  {Says(its)}"));
                        }
                        catch (System.Exception ex) { wrong.Add(Seen(seed, file, value, $"`{place}`: {ex.GetType().Name} {ex.Message}")); }
                    }
                    if (wrong.Count >= 3) return;
                    var row = 0;
                    if (item is Dict dict) foreach (var entry in dict.Entries(Ctx)) await Look(entry.Peek(), $"{place}.{entry.Name}", whole ?? item);
                    if (item is Rows rows) foreach (var one in rows.Items(Ctx)) await Look(one.Peek(), $"{place}[{row++}]", whole ?? item);
                }
            }
        }
        await Assert.That(wrong.Count).IsEqualTo(0).Because(string.Concat(wrong));
        await Assert.That(kept).IsGreaterThan(files);
    }

    [Test]
    public Task S531_EachTypeAValueHas_KeptAndOpened_IsThatType() => EachIsKept(files: 150, values: 8);

    // what an option says of an object that the file says too is only that value's, and no place in the file says it all
    [Test]
    public Task S531_EachWholeThatIsAnOption_KeptAndOpened_IsThatType() => EachIsKept(files: 60, values: 8, hasAnyOf: true);

    [Test, Explicit]
    public Task S531_Kept_Long() => EachIsKept(files: 4000, values: 20, from: LongSeed);

    [Test, Explicit]
    public Task S531_Option_Long() => EachIsKept(files: 4000, values: 20, hasAnyOf: true, from: LongSeed);
}
