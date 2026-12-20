namespace PLang.Tests;

/// <summary>
/// Test-only helper that stamps the authored-template flag on an action's
/// %ref%-bearing parameters, mirroring what the data reader does when it reads a row
/// (<c>app.data.reader</c>, the string arm): a parameter whose raw string face carries a <c>%var%</c> hole is
/// declared with <c>type.template = "plang"</c> so it resolves live at dispatch.
/// Tests author actions the way the builder does; the .pr carries this flag.
/// </summary>
public static class TemplateStamp
{
    /// <summary>Stamps <paramref name="action"/>'s parameters with <paramref name="context"/>'s types.</summary>
    public static void Apply(global::app.goal.step.action.@this action, global::app.actor.context.@this context)
    {
        Stamp(action.Property, context);
        Stamp(action.Default, context);
    }

    private static void Stamp(global::app.type.property.list.@this properties, global::app.actor.context.@this context)
    {
        foreach (var p in properties.ToList())
        {
            var item = p.Value;
            if (item == null) continue;
            var raw = item.RawText;
            if (raw != null)
            {
                // Leaf: a %ref% text is declared a template, so its value is born one.
                if (new global::app.type.item.variable.parser.@this(raw, context.App.type.list).Variable.Count > 0)
                {
                    var declared = context.App.type.list[new global::app.type.@this(p.Type.Name, p.Type.kind.Name, p.Type.Strict, new global::app.type.item.template.kind.plang.@this()), context];
                    properties.Set(new global::app.type.property.@this
                    {
                        Name = p.Name, Type = declared, Properties = p.Properties,
                        Value = PLang.Tests.Shared.Make.Built(context, p.Name, raw, declared).Peek(),
                    });
                }
                continue;
            }
            // Container: rebuild it as a template-flagged container with flagged %ref% leaves —
            // the shape a %ref%-bearing container has on the wire — and mark its row, as the
            // builder does: the row's marker is what a read trusts.
            var stamped = StampItem(item, context);
            if (stamped != null && !ReferenceEquals(stamped, item))
                properties.Set(new global::app.type.property.@this
                {
                    Name = p.Name, Properties = p.Properties, Value = stamped,
                    Type = context.App.type.list[new global::app.type.@this(p.Type.Name, p.Type.kind.Name, p.Type.Strict, new global::app.type.item.template.kind.plang.@this()), context],
                });
        }
    }

    // The template-flagged form of a built value: null when nothing needs stamping,
    // a stamped copy otherwise. Mirrors the wire's authored container read.
    private static global::app.type.item.@this? StampItem(
        global::app.type.item.@this instance, global::app.actor.context.@this context)
    {
        switch (instance)
        {
            case global::app.type.item.text.@this t:
            {
                // A build-time stamp with no .pr list: parse the content for its variables (896 allows this off
                // the .pr-read path). The stamped text is born holding a {text, kind, template: plang} type.
                var parsed = new global::app.type.item.variable.parser.@this(t.ToString(), context.App.type.list).Variable;
                return t.Type.Template == null && parsed.Count > 0
                    ? new global::app.type.item.text.@this(t.ToString(),
                        context.App.type.list[new global::app.type.@this("text", typeof(global::app.type.item.text.@this),
                            t.Type.kind.IsEmpty ? null : t.Type.kind.Name, false, new global::app.type.item.template.kind.plang.@this()), context],
                        parsed)
                    : null;
            }

            case global::app.type.item.list.@this l when l.Type.Template == null:
            {
                var items = l.Items(context).ToList();   // materialize once — entries rebind in place
                bool any = false;
                foreach (var entry in items) any |= StampEntry(entry, context);
                return any ? new global::app.type.item.list.@this(items, context.App.type.list[
                    new global::app.type.@this("list", null, false, new global::app.type.item.template.kind.plang.@this()), context]) : null;
            }

            case global::app.type.item.dict.@this d when d.Type.Template == null:
            {
                var entries = d.Entries(context).ToList();
                bool any = false;
                foreach (var entry in entries) any |= StampEntry(entry, context);
                if (!any) return null;
                var stampedDict = new global::app.type.item.dict.@this(context.App.type.list[
                    new global::app.type.@this("dict", null, false, new global::app.type.item.template.kind.plang.@this()), context]);
                foreach (var entry in entries) stampedDict = stampedDict.Set(entry);
                return stampedDict;
            }

            default:
                return null;
        }
    }

    // Rebinds one container entry to its stamped form. True when the entry holds a stamp.
    private static bool StampEntry(global::app.data.@this entry, global::app.actor.context.@this context)
    {
        var inner = entry.Peek();
        var stamped = StampItem(inner, context);
        if (stamped != null && !ReferenceEquals(stamped, inner))
            entry.SetValueDirect(stamped);
        return (stamped ?? inner).Type.Template != null;
    }

    /// <summary>
    /// Builds a Data whose CONTAINER value carries the authored-template flag
    /// explicitly — the shape a %ref%-bearing container has once it rides the wire:
    /// <c>Template = new global::app.type.item.template.kind.plang.@this()</c> on the container AND on each %ref% text leaf, so
    /// the render door (<c>Value</c>) resolves the nested refs. Scalar
    /// %ref% values carry the flag via a flagged <c>text</c> type at the call site;
    /// this helper is for list/dict values only.
    /// </summary>
    public static global::app.data.@this Container(
        string name, object? raw, global::app.actor.context.@this context)
        => new global::app.data.@this(name, Build(raw, context), context: context);

    private static global::app.type.item.@this Build(object? raw, global::app.actor.context.@this context)
    {
        switch (raw)
        {
            case string s when new global::app.type.item.variable.parser.@this(s, context.App.type.list).Variable.Count > 0:
                return new global::app.type.item.text.@this(s, context.App.type.list[new global::app.type.@this("text", typeof(global::app.type.item.text.@this), null, false, new global::app.type.item.template.kind.plang.@this()), context]);

            case IDictionary<string, object?> d:
            {
                var dict = new global::app.type.item.dict.@this(new global::app.type.@this("dict", typeof(global::app.type.item.dict.@this), null, false, new global::app.type.item.template.kind.plang.@this()));
                foreach (var kv in d)
                    dict = dict.Set(new global::app.data.@this(kv.Key, Build(kv.Value, context), context: context));
                return dict;
            }

            case System.Collections.IEnumerable e and not string:
            {
                var items = new List<global::app.data.@this>();
                foreach (var el in e)
                    items.Add(new global::app.data.@this("", Build(el, context), context: context));
                return new global::app.type.item.list.@this(items, context.App.type.list[
                    new global::app.type.@this("list", null, false, new global::app.type.item.template.kind.plang.@this()), context]);
            }

            // A literal leaf (holeless string, number, bool) — built as its plain type.
            default:
                return global::app.type.item.@this.Create(raw, context);
        }
    }
}
