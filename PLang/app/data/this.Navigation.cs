namespace app.data;

/// <summary>
/// Data — navigation concern. A path from a value (<c>choices[0].message</c>, <c>[0]</c>,
/// <c>!type</c>, <c>text.grep("x")</c>) is read by the variable parser into the same hops a
/// variable's code runs, started from this Data; a single step is the item's own door.
/// </summary>
public partial class @this
{
    /// <summary>
    /// What this value holds at <paramref name="path"/>. Never returns null — a path that doesn't
    /// parse or doesn't reach answers the reason.
    /// </summary>
    public async System.Threading.Tasks.ValueTask<@this> Get(string path)
    {
        if (string.IsNullOrEmpty(path))
            return this;
        var parser = new global::app.type.item.variable.parser.@this(path, _context!.App.type.list);
        if (parser.Path() is not { } code)
            return _context.Error(parser.Error[0]);
        return await code.Start(Context, this);
    }

    /// <summary>
    /// Writes <paramref name="value"/> as this value's child at <paramref name="key"/> —
    /// <paramref name="isIndex"/> tells a position (<c>[0]</c>) from a member (<c>.name</c>). The item
    /// owns the write; this Data rebinds when the item comes back replaced (a json host materialises
    /// into a dict; a clr host mutates in place, so identity holds). When this Data is a variable's own binding
    /// (<paramref name="keeps"/>), a member its value can't take is kept beside it (<see cref="Property"/>). Answers this Data.
    /// </summary>
    public async System.Threading.Tasks.ValueTask<@this> Set(string key, bool isIndex, object? value, bool keeps = false)
    {
        // Setting a member needs the content: a source-backed value (a `%cfg%` still raw json, a template
        // container still a wire) is read so the write lands on the PARSED value, not the raw form — a json
        // source parses once and the Data keeps it. The write target is the read value itself —
        // a cacheable source rebinds through the door, but a re-resolving template container (Cacheable=false)
        // never rebinds, so relying on Peek() would land the write on the stale wire. Use the read value
        // directly and rebind to the written result, which snapshots a template container into its plain
        // resolved form on first write (correct for a dict built up across several sets).
        var before = Error;
        var target = await Value();
        // the read failed (the value didn't parse, or its type declined it): that is the write's answer
        if (Error != null && !ReferenceEquals(Error, before)) return _context?.Error(Error) ?? this;

        if (target is null)
            return _context?.NotFound(key) ?? this;

        // The value takes the child, or answers why it can't — `set %!app.goal.list.setting.foo% = 1` is a program's
        // mistake, answered as one.
        @this answer;
        // a value the child refuses outright (a reserved key) says why
        try { answer = await target.Set(key, isIndex, value, _context!); }
        catch (global::app.error.AppException ex) { return _context?.Error(ex.Error) ?? this; }
        if (!answer.Success)
        {
            if (!answer.Error!.Status.IsNotFound) return _context?.Error(answer.Error) ?? this;
            // a variable's own binding (keeps) holds a property its value has no place for (`set %name.lang% = "is"`); a
            // plain value inside another has nowhere to keep one
            if (keeps && !isIndex)
            {
                Property.Add(key, value as @this ?? new @this(key, value, context: _context));
                Changed();
                return this;
            }
            return _context?.Error(new global::app.error.@this(
                $"{answer.Error.Message}: %{Path}% is a {target.Type.Name} inside another value, and has nowhere to keep a property",
                "CannotSetChild", 400)) ?? this;
        }
        if (!ReferenceEquals(answer.Peek(), Peek())) SetValue(answer.Peek());
        return this;
    }

    /// <summary>This Data changed: a signature it held covers content it no longer holds, so it goes, and the Data names
    /// no signer, and no sender, for what they never signed. A write that lands through a path changed what the root covers; a repoint
    /// drops it itself too (<see cref="SetValue"/>). What it came encrypted with stays, but for a closed value that arrived:
    /// that one stands as a layer only under the signature it came with.</summary>
    internal void Changed()
    {
        _signature = null;
        if (IsClosed && _encryption!.Arrived) _encryption = null;
    }

}
