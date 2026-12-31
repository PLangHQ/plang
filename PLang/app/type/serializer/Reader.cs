namespace app.type.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for <c>type</c> — a type
/// DESCRIPTOR. A <c>type</c> value does not describe content; it describes a plang type
/// (e.g. <c>number/long</c>), so it materializes to the type ENTITY itself
/// (<see cref="app.type.@this"/>, which IS an <c>item.@this</c>) — the consumer reads its
/// <c>.Name</c>/<c>.Kind</c>/<c>.ClrType</c> (e.g. <c>variable.set</c>'s <c>as</c> clause).
/// It is written as its name, or as <c>{name, kind?, strict?, template?, schema?}</c>, and a word that is
/// none of these is refused.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        // Token-parse the descriptor {name, kind?, strict?, template?} — the symmetric mirror of
        // type.@this.Write; no STJ, no per-type converter. Field names are written lowercase.
        // the app's type of types by reference, with the kind the reader is handed (none: the type itself)
        var types = reader.Context.App.type.list[typeof(global::app.type.@this)];
        if (reader.Null()) return new global::app.type.item.@null.@this(types.Kinded(kind));
        // a type written as its name (`"path"`) is the type that name names
        var list = reader.Context.App.type.list;
        // One with a schema answers as it was written, letters kept, for `type.Select` to make when the step runs: its
        // file is read then. Written by the step itself it is of the type `type`; holding a variable, or in what came in,
        // it is a text or a dict like any other.
        var step = reader.Source is { IsBuilt: true, Variable.Count: 0 };
        if (reader.Peek() == global::app.type.format.TokenKind.String)
        {
            var word = reader.String();
            return global::app.type.schema.@this.IsFile(word) ? new global::app.type.item.text.@this(word, step ? types : list["text"])
                : list[new global::app.type.@this(word), reader.Context];
        }
        reader.BeginObject();
        string? name = null, typeKind = null, template = null; bool? strict = null;
        // a name or a kind with a variable in it, kept as written: what it says is known when the step runs
        global::app.type.item.@this? filled = null, filledKind = null;
        global::app.type.item.@this? nested = null;
        object? schema = null;
        global::app.type.schema.@this? kept = null;
        // the fields it has said, a bit each: two readers could each take another one
        var said = 0;
        while (reader.NextName(out var field))
        {
            var bit = field switch { "name" => 1, "kind" => 2, "strict" => 4, "template" => 8, "schema" => 16, _ => 0 };
            if ((said & bit) != 0)
                throw new global::app.error.DeclinedException(new global::app.error.@this(
                    $"a type says each field once, and here '{field}' is said twice", "SignatureInvalid", 400));
            said |= bit;
            switch (field)
            {
                case "name" when reader.Source is { Variable.Count: > 0 } && reader.Peek() == global::app.type.format.TokenKind.String:
                                 var word = reader.Context.Json.Entry(ref reader);
                                 name = word?.ToString(); filled = word is global::app.type.item.@this { HasVariable: true } named ? named : null; break;
                case "kind" when reader.Source is { Variable.Count: > 0 } && reader.Peek() == global::app.type.format.TokenKind.String:
                                 var of = reader.Context.Json.Entry(ref reader);
                                 typeKind = of?.ToString(); filledKind = of is global::app.type.item.@this { HasVariable: true } kinded ? kinded : null; break;
                case "name":     name = reader.String(); break;
                // a kind nests: its value is a type itself ({list, kind: {list, kind: path}}). Read that
                // inner type, which the outer's element kind then holds; a bare string is a simple kind name.
                case "kind" when reader.Peek() == global::app.type.format.TokenKind.Object:
                                 nested = Read(ref reader, null); break;
                case "kind":     typeKind = reader.String(); break;
                case "strict":   strict = reader.Bool(); break;
                case "template": template = reader.String(); break;
                // in what plang itself kept, it is the one the value was made by: no step wrote it, and nobody sent it
                case "schema" when reader.Source is not { IsBuilt: true } && reader.View.Shows(global::app.type.schema.@this.Member, tagged: true):
                                 kept = Kept(ref reader); break;
                case "schema":   schema = reader.Context.Json.Entry(ref reader); break;
                default:
                    throw new global::app.error.DeclinedException(new global::app.error.@this(
                        $"a type has no '{field}'. It is written with: name, kind, strict, template, schema", "TypeInvalid", 400));
            }
        }
        reader.EndObject();
        if (schema != null || global::app.type.schema.@this.IsFile(name) || global::app.type.schema.@this.IsFile(typeKind)
            || nested is global::app.type.item.dict.@this
            || filled != null || filledKind != null)
        {
            var written = new global::app.type.item.dict.@this(step ? types : list["dict"]);
            if (name != null) written = written.Set("name", (object?)filled ?? name);
            if (nested != null || typeKind != null) written = written.Set("kind", (object?)nested ?? (object?)filledKind ?? typeKind);
            if (schema != null) written = written.Set("schema", schema);
            // neither goes with a schema: kept as written, so it is refused by its name
            if (strict != null) written = written.Set("strict", strict);
            if (template != null) written = written.Set("template", template);
            return written;
        }
        if (name == null) return new global::app.type.item.@null.@this(types.Kinded(kind));
        // Born through the types: an alias (string) canonicalises and the type carries its class; a
        // name no type answers to stays as written, for the reader of the type to judge. The template is the kind
        // its name names; a name that is no kind of template is refused here, saying the kinds.
        global::app.type.item.template.kind.@this? marked = null;
        if (template != null)
        {
            // the template kinds are a closed set, a kind of choice: the set names its member
            var set = reader.Context.App.type.list[typeof(global::app.type.item.choice.@this<global::app.type.item.template.kind.@this>)].kind
                as global::app.type.item.choice.set.@this;
            if (set?.Values is not { } kinds || !kinds.Contains(template, System.StringComparer.OrdinalIgnoreCase))
                throw new global::app.error.DeclinedException(new global::app.error.@this(
                    $"'{template}' is no kind of template. Valid: {string.Join(", ", set?.Values ?? [])}", "TemplateInvalid", 400));
            marked = (global::app.type.item.template.kind.@this)set.Member(template);
        }
        // a nested kind: the outer holds the inner type as its element kind ({list, kind: {list, kind: path}})
        if (nested is global::app.type.@this inner)
        {
            var entry = list[new global::app.type.@this(name), reader.Context];
            // a type the app doesn't hold keeps its kind as the name it is, as it keeps its own
            var element = entry.kind.Coin(inner) ?? (list.Contains(name) ? throw new global::app.error.DeclinedException(
                new global::app.error.@this($"a {entry.Name} can't be of '{inner.Face}'", "TypeInvalid", 400)) : new(inner.Name));
            return new global::app.type.@this(entry, element, strict == true, marked) { Schema = kept };
        }
        if (kept != null)
        {
            var type = list[name].Kinded(string.IsNullOrEmpty(typeKind) ? null : typeKind);
            return new global::app.type.@this(type.Family, type.kind.IsEmpty ? null : type.kind, strict == true, marked) { Schema = kept };
        }
        // a message names a type per value: one the app has is asked by its name, with nothing made to ask it
        if (strict != true && list.Contains(name)) return list[name].Kinded(string.IsNullOrEmpty(typeKind) ? null : typeKind, marked);
        return list[new global::app.type.@this(name, typeKind, strict == true, marked), reader.Context];
    }

    // The schema a kept type was written with (`type.Identify`): where a file says it, with where the one it goes by is
    // when that is another, or its fields.
    private global::app.type.schema.@this Kept<TReader>(ref TReader reader)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        if (reader.Peek() == global::app.type.format.TokenKind.String)
            return context.App.type.list.schema.Address(reader.String(), null, context);
        if (reader.Peek() == global::app.type.format.TokenKind.Array)
        {
            var address = new System.Collections.Generic.List<string>();
            reader.BeginArray();
            while (reader.NextElement()) address.Add(reader.String());
            reader.EndArray();
            return address is [var place, var by] ? context.App.type.list.schema.Address(place, by, context) : throw Refused();
        }
        var property = new global::app.type.property.list.@this();
        reader.BeginObject();
        while (reader.NextName(out var field))
            property.Add(new global::app.type.property.@this { Name = field, Type = Read(ref reader, null) as global::app.type.@this ?? throw Refused() });
        reader.EndObject();
        return new global::app.type.schema.written.@this(property, []);

        System.Exception Refused() => new global::app.error.DeclinedException(new global::app.error.@this(
            "a kept type's schema is written as where a file says it, or as its fields", "TypeInvalid", 400));
    }
}
