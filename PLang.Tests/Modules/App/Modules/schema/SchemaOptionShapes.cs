namespace PLang.Tests.App.Modules.schema;

/// <summary>schema test.md row 29 (212): a field the file declares, and an <c>anyOf</c> option that says more of it, or a part
/// that says more of each row. Each with the data the file takes, the path to what the option adds, what
/// stands there, and a path beside it that no option has.</summary>
public static class SchemaOptionShapes
{
    public sealed record Shape(string File, string Data, string Added, string Value, string Nothing, string? Beside = null);

    /// <summary>The file one shape builds on.</summary>
    public const string Base = """{"type":"object","properties":{"street":{"type":"string"},"geo":{"type":"object","properties":{"lat":{"type":"string"}}}}}""";

    private static Shape Pay(string file, string data, string added, string value)
        => new(file, data, $"%form.pay.{added}%", value, "%form.pay.nope%");

    public static readonly IReadOnlyDictionary<string, Shape> All = new Dictionary<string, Shape>
    {
        ["1 the second option fits"] = Pay("""
            {"type":"object","properties":{"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
             "anyOf":[{"properties":{"pay":{"properties":{"card":{"type":"string"}},"required":["card"]}}},
                      {"properties":{"pay":{"properties":{"iban":{"type":"string"}},"required":["iban"]}}}]}
            """, """{"pay":{"kind":"k","iban":"i"}}""", "iban", "i"),
        ["2 told apart by a const"] = Pay("""
            {"type":"object","properties":{"kind":{"type":"string"},"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
             "anyOf":[{"properties":{"kind":{"const":"card"},"pay":{"properties":{"card":{"type":"string"}}}}},
                      {"properties":{"kind":{"const":"bank"},"pay":{"properties":{"iban":{"type":"string"}}}}}]}
            """, """{"kind":"bank","pay":{"iban":"i"}}""", "iban", "i"),
        ["3 anyOf under then"] = Pay("""
            {"type":"object","properties":{"k":{"type":"string"},"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
             "if":{"required":["k"]},"then":{"anyOf":[{"properties":{"pay":{"properties":{"card":{"type":"string"}}}}}]}}
            """, """{"k":"y","pay":{"card":"c"}}""", "card", "c"),
        ["4 then under anyOf"] = Pay("""
            {"type":"object","properties":{"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
             "anyOf":[{"if":{"required":["pay"]},"then":{"properties":{"pay":{"properties":{"card":{"type":"string"}}}}}}]}
            """, """{"pay":{"card":"c"}}""", "card", "c"),
        ["5 on rows"] = new("""
            {"type":"object","properties":{"items":{"type":"array","items":{"type":"object","properties":{"name":{"type":"string"}}}}},
             "anyOf":[{"properties":{"items":{"items":{"properties":{"extra":{"type":"string"}}}}}}]}
            """, """{"items":[{"name":"n","extra":"e"}]}""", "%form.items[0].extra%", "e", "%form.items[0].nope%"),
        ["6 in a row"] = new("""
            {"type":"object","properties":{"items":{"type":"array","items":
              {"type":"object","properties":{"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
               "anyOf":[{"properties":{"pay":{"properties":{"card":{"type":"string"}}}}}]}}}}
            """, """{"items":[{"pay":{"card":"c"}}]}""", "%form.items[0].pay.card%", "c", "%form.items[0].pay.nope%"),
        ["7 a field of the file built on"] = new("""
            {"type":"object","properties":{"home":{"$ref":"base.schema.json"}},
             "anyOf":[{"properties":{"home":{"properties":{"zip":{"type":"string"}}}}}]}
            """, """{"home":{"zip":"1"}}""", "%form.home.zip%", "1", "%form.home.nope%"),
        ["8 two levels down"] = new("""
            {"type":"object","properties":{"a":{"type":"object","properties":{"b":{"type":"object","properties":{"c":{"type":"string"}}}}}},
             "anyOf":[{"properties":{"a":{"properties":{"b":{"properties":{"d":{"type":"string"}}}}}}}]}
            """, """{"a":{"b":{"d":"d"}}}""", "%form.a.b.d%", "d", "%form.a.b.nope%"),
        ["9 additionalProperties refined"] = new("""
            {"type":"object","properties":{"a":{"type":"string"}},"additionalProperties":{"type":"object","properties":{"b":{"type":"string"}}},
             "anyOf":[{"additionalProperties":{"properties":{"c":{"type":"string"}}}}]}
            """, """{"a":"a","zz":{"b":"b","c":"c"}}""", "%form.zz.c%", "c", "%form.zz.nope%"),
        ["10 an option says more of each row of the list it is"] = new(Rows, """[{"name":"n","extra":"e"}]""",
            "%form[0].extra%", "e", "%form[0].nope%"),
        ["11 a then says more of each row of the list it is"] = new("""
            {"type":"array","items":{"type":"object","properties":{"name":{"type":"string"}}},
             "if":{"minItems":1},"then":{"items":{"properties":{"extra":{"type":"string"}}}}}
            """, """[{"name":"n","extra":"e"}]""", "%form[0].extra%", "e", "%form[0].nope%"),
        ["12 a then says more of additionalProperties"] = new("""
            {"type":"object","additionalProperties":{"type":"object","properties":{"b":{"type":"string"}}},
             "if":{"minProperties":1},"then":{"additionalProperties":{"properties":{"c":{"type":"string"}}}}}
            """, """{"zz":{"b":"b","c":"c"}}""", "%form.zz.c%", "c", "%form.zz.nope%", Beside: "%form.zz.b%"),
    };

    /// <summary>A list, with an option that says more of each row.</summary>
    public const string Rows = """
        {"type":"array","items":{"type":"object","properties":{"name":{"type":"string"}}},
         "anyOf":[{"items":{"properties":{"extra":{"type":"string"}}}}]}
        """;

    public static IEnumerable<string> Names() => All.Keys;
}
