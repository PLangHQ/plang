namespace app.type.item.variable.code;

/// <summary>
/// A member: <c>.address</c>, <c>."key.with.dots"</c> — the value navigates itself by name. A name
/// starting with <c>!</c> (<c>!cost</c>, <c>!type</c>, <c>!path</c>) reads the binding instead of
/// the value's content: what plang says of it (Data's own members, the value's facts, the facts of what
/// it came from), then its Properties — whether <c>cost</c> is a Property is only known at run, so that
/// order is this step's own lookup. A name plang has an answer for isn't written. Who signed the value
/// (<c>!signature</c>), who sent it (<c>!sender</c>) and what it came encrypted with (<c>!encryption</c>) are never a
/// Property's to say.
/// </summary>
public sealed class Property : Hop
{
    /// <summary>The member's name; a <c>!</c> first reads the binding.</summary>
    public string Name { get; }

    internal Property(string text, string name, Hop? next, global::app.type.@this type) : base(text, next, type) => Name = name;

    public override string Kind => "property";

    protected override System.Threading.Tasks.ValueTask Piece(global::app.type.format.IWriter writer) { writer.String(Name); return default; }

    internal bool IsBinding => Name.StartsWith('!');

    // Whether it asks who signed the value (`!signature`).
    private bool IsSignature => IsBinding
        && Name.AsSpan(1).Equals(nameof(global::app.data.@this.Signature), System.StringComparison.OrdinalIgnoreCase);

    // Whether it asks who sent the value (`!sender`).
    private bool IsSender => IsBinding
        && Name.AsSpan(1).Equals(nameof(global::app.data.@this.Sender), System.StringComparison.OrdinalIgnoreCase);

    // Whether it asks what the value came encrypted with (`!encryption`).
    private bool IsEncryption => IsBinding
        && Name.AsSpan(1).Equals(nameof(global::app.data.@this.Encryption), System.StringComparison.OrdinalIgnoreCase);

    /// <summary>A member is the value's own content; a binding (<c>%x!context%</c>) reaches past the value into
    /// what holds it.</summary>
    internal override bool IsProgram => !IsBinding;

    /// <summary>The field by its name.</summary>
    internal override global::app.type.@this? Of(global::app.type.@this type) => IsBinding ? base.Of(type) : Field(type, Name);

    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Start(
        global::app.data.@this? previous, global::app.actor.context.@this context)
    {
        if (previous is null) return context.NotFound(Name);
        if (!IsBinding)
        {
            var read = await previous.Peek().Get(previous, Name);
            // a property a program added to a variable's own value is kept beside it in its binding — read after the
            // value's own, there and wherever the binding's copy went (a list's row); never a `!` property: those are
            // the variable's, read with !
            if ((read.Success && read.IsInitialized) || !previous.HasProperty || previous.Property[Name] is not { } added) return read;
            var value = await added.Value();
            // one that can't be read says why, never that there is nothing there
            return added.Error is { } error ? context.Error(error) : new global::app.data.@this(Name, value, parent: previous);
        }

        if (IsSignature) return await Signature(previous);
        if (IsSender) return await Sender(previous);
        if (IsEncryption) return await Encryption(previous);

        var fact = await Fact(previous);
        if (fact != null && IsAnswer(fact)) return fact;
        // the properties came with the value, from whoever sent it, so they answer only what plang has nothing for
        var key = Name[1..];
        if (previous.HasProperties && previous.Properties.ContainsKey(key))
            return new global::app.data.@this(key, previous.Properties[key], parent: previous);

        return fact ?? previous.Context?.NotFound(key) ?? context.NotFound(key);
    }

    // What plang says of the value under this name, the first that holds something: Data's own members (Name, Type,
    // Error, Success, …), a fact about the thing the value is (a file's !path, !size, !kind; a url's !host), never its
    // content's, then a fact of what it came from (a read file the use narrowed to the dict it parses to). One that is
    // there and holds nothing answers its null when nothing after it does; a name plang has nothing for, null.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this?> Fact(global::app.data.@this previous)
    {
        var key = Name[1..];
        global::app.data.@this? empty = null;
        var member = typeof(global::app.data.@this).GetProperty(key, Public)
                     ?? previous.GetType().GetProperty(key, Public);
        if (member != null)
        {
            var value = member.GetValue(previous);
            // a Data is never a value: the one a value sits in is itself the answer
            var data = value as global::app.data.@this ?? new global::app.data.@this(key, value, parent: previous);
            if (IsAnswer(data)) return data;
            empty = data;
        }
        if (await previous.Peek().Fact(key, previous) is { } fact)
        {
            if (IsAnswer(fact)) return fact;
            empty ??= fact;
        }
        return await previous.Peek().history.Fact(key, previous) ?? empty;
    }

    // Whether `fact` settles the name: it holds something, or says why it can't be had (an error, a question that waits).
    // A question holds nothing, so it is known by what it is; `Exits` would make the fact's type on every read.
    private bool IsAnswer(global::app.data.@this fact)
        => !fact.Success || !fact.Peek().IsNull || fact.Peek() is global::app.IExitsGoal;

    // Who signed the value: the binding's own signature, else, for content nobody has used yet, the reference's to say.
    // Never the properties, which came with the value from whoever sent it, nor what the value came from: a value
    // changed since isn't what was signed.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Signature(global::app.data.@this previous)
    {
        var key = Name[1..];
        if (previous.Signature == null && await previous.Peek().Fact(key, previous) is { } signature) return signature;
        return new global::app.data.@this(key, previous.Signature
            ?? new global::app.type.item.signature.list.@this(previous.Context.App.type.list["signature"]), parent: previous);
    }

    // Who sent the value, asked as who signed it is; one made here was sent by nobody.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Sender(global::app.data.@this previous)
    {
        var key = Name[1..];
        if (previous.Sender == null && await previous.Peek().Fact(key, previous) is { } sender) return sender;
        return new global::app.data.@this(key, previous.Sender, parent: previous);
    }

    // What the value came encrypted with, asked as who signed it is; one that is still closed answers itself.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Encryption(global::app.data.@this previous)
    {
        var key = Name[1..];
        if (previous.Encryption == null && await previous.Peek().Fact(key, previous) is { } encryption) return encryption;
        return new global::app.data.@this(key, previous.Encryption, parent: previous);
    }

    /// <summary>A member's slot is the parent's child by that name, kept by the parent for the write; a <c>!</c> name's is
    /// what its read reaches.</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Slot(
        global::app.data.@this parent, global::app.actor.context.@this context)
        => IsBinding ? await Start(parent, context) : await parent.Peek().Child(parent, Name, isIndex: false);

    /// <summary>A <c>!</c> name written straight on the root (it is the last step) writes on the variable as it is — it
    /// must exist; any other write goes into what the root holds.</summary>
    internal override bool IsInto => !IsBinding || Next is not null;

    /// <summary>A member takes the value as the parent's child; a <c>!</c> name lands in the
    /// binding's Properties.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.data.@this> Set(
        global::app.data.@this? parent, object? value, global::app.actor.context.@this context)
        => Set(parent, value, context, binding: false, Asked.All);

    private protected override System.Threading.Tasks.ValueTask<string> Place(global::app.actor.context.@this context) => new(Name);

    /// <summary>A member written on a variable's binding (<paramref name="binding"/>) that its value can't take is kept
    /// in the binding (<c>set %name.lang% = "is"</c>).</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(global::app.data.@this? parent, object? value,
        global::app.actor.context.@this context, bool binding, Asked asked)
    {
        if (parent is null) return context.NotFound(Name);
        if (!IsBinding) return await Put(parent, Name, isIndex: false, value, context, binding, asked);
        if (IsSignature)
            return context.Error(new global::app.error.@this(
                $"%{parent.Name}!signature% can't be written: only signing a value says who signed it (`sign %{parent.Name}%`)", "VariableNotWritable", 400));
        if (IsSender)
            return context.Error(new global::app.error.@this(
                $"%{parent.Name}!sender% can't be written: only the message or file a value came in says who sent it", "VariableNotWritable", 400));
        if (IsEncryption)
            return context.Error(new global::app.error.@this(
                $"%{parent.Name}!encryption% can't be written: only encrypting a value encrypts it (`encrypt %{parent.Name}%`)", "VariableNotWritable", 400));
        if (!parent.IsInitialized)
            return context.Error(new global::app.error.VariableNotFound(parent.Name));
        // it could never be read back
        if (await Fact(parent) is { } fact && IsAnswer(fact))
            return context.Error(new global::app.error.@this(
                $"%{parent.Name}{Name}% can't be written: plang says what it is", "VariableNotWritable", 400));

        try
        {
            parent.Properties[Name[1..]] = value is global::app.data.@this data ? await data.Value() : value;
        }
        catch (System.ArgumentException ex)
        {
            return context.Error(new global::app.error.@this(ex.Message, "InvalidPropertyValue", 400));
        }
        return parent;
    }

    private const System.Reflection.BindingFlags Public = System.Reflection.BindingFlags.Public
        | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase;
}
