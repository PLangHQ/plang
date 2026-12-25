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
            return list.schema.IsFile(word) ? new global::app.type.item.text.@this(word, step ? types : list["text"])
                : list[new global::app.type.@this(word), reader.Context];
        }
        reader.BeginObject();
        string? name = null, typeKind = null, template = null; bool strict = false;
        global::app.type.item.@this? nested = null;
        object? schema = null;
        while (reader.NextName(out var field))
        {
            switch (field)
            {
                case "name":     name = reader.String(); break;
                // a kind nests: its value is a type itself ({list, kind: {list, kind: path}}). Read that
                // inner type, which the outer's element kind then holds; a bare string is a simple kind name.
                case "kind" when reader.Peek() == global::app.type.format.TokenKind.Object:
                                 nested = Read(ref reader, null); break;
                case "kind":     typeKind = reader.String(); break;
                case "strict":   strict = reader.Bool(); break;
                case "template": template = reader.String(); break;
                case "schema":   schema = reader.Context.Json.Entry(ref reader); break;
                default:
                    throw new global::app.error.DeclinedException(new global::app.error.@this(
                        $"a type has no '{field}'. It is written with: name, kind, strict, template, schema", "TypeInvalid", 400));
            }
        }
        reader.EndObject();
        if (schema != null || list.schema.IsFile(name) || list.schema.IsFile(typeKind) || nested is global::app.type.item.dict.@this)
        {
            var written = new global::app.type.item.dict.@this(step ? types : list["dict"]);
            if (name != null) written = written.Set("name", name);
            if (nested != null || typeKind != null) written = written.Set("kind", (object?)nested ?? typeKind);
            if (schema != null) written = written.Set("schema", schema);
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
            var element = new global::app.type.item.list.kind.element.@this(entry, inner);
            return new global::app.type.@this(entry, element, strict, marked);
        }
        // a message names a type per value: one the app has is asked by its name, with nothing made to ask it
        if (!strict && list.Contains(name)) return list[name].Kinded(string.IsNullOrEmpty(typeKind) ? null : typeKind, marked);
        return list[new global::app.type.@this(name, typeKind, strict, marked), reader.Context];
    }
}
