namespace app.module.file;

/// <summary>
/// <c>read X</c> lands a reference to what is at X — a <c>file</c>, a <c>url</c> or a <c>directory</c> —
/// with nothing read; the content is that reference's own value, read at first touch. The path knows what
/// reading it lands.
/// </summary>
[Action("read")]
public partial class Read : IContext
{
    [IsNotNull]
    public partial data.@this<path> Path { get; init; }

    /// <summary>The kind of template the content is ("load vars": plang — its %variables% filled from memory); none,
    /// it is read as written.</summary>
    public partial data.@this<global::app.type.item.choice.@this<global::app.type.item.template.kind.@this>>? Template { get; init; }

    /// <summary>The type the content is read as — the step's <c>as &lt;type&gt;</c> force. None given, the location's
    /// extension decides the reference's kind (<c>notes.md</c> → <c>{file, md}</c>); given, the content is born as
    /// that type through its own birth (<c>as text</c> → the characters, a plain <c>text</c>), beating the extension.</summary>
    public partial data.@this<global::app.type.@this>? Type { get; init; }

    /// <summary>How a signature the content carries is judged at this read (<c>ignore nonce</c>): the options the step
    /// names, laid over the signing setting for this read alone; none, the signing setting as it stands.</summary>
    public partial data.@this<global::app.module.signing.setting.@this>? Signature { get; init; }

    // The step forced an `as <type>`: its Type slot holds one. Read by Start (what it lands) and Build (what a
    // capturing step takes).
    private async Task<bool> Typed() => await Type.Value() is not null;

    // A Signature the step names is laid on this read's own frame while the read runs (its context reads it there, a goal
    // an event starts inside does not), and is gone when the read answers: what the read lands holds the step's context.
    // With no frame to hold it (an action composed in C# with no stack) the read judges as the settings stand.
    public async Task<data.@this> Start()
    {
        if (Signature is not { IsInitialized: true } || Context.call.Current is not { } frame) return await Land();
        return await Signature.Use(setting => frame.Lay(new global::app.actor.setting.@this(Context, Context.Setting, setting), Land));
    }

    // No Type given: a Template is opened once and its kind handed to the read, else the read lands a reference the
    // extension types. A Type given reads the bytes now and the declared type makes itself from them through its own
    // birth (as text → the characters), the file its origin — so the value landed is that type, not a file reference.
    private async Task<data.@this> Land()
    {
        var typed = await Typed();
        return await Path.Use(async path => typed
            ? await Type!.Use(async type =>
            {
                var bytes = await path.Bytes(Context);
                return bytes.Success && !bytes.Exits
                    ? await type.Create((await bytes.Value())?.Value, Context, path.Name.ToString(), path)
                    : bytes;
            })
            // a template that holds nothing is none; one that can't be read, or asks, is the answer
            : await Template.Value() is null && Template is { Success: true, Exits: false }
                ? await path.Read(Context)
                : await Template.Use(kind => path.Read(Context, kind.Value)));
    }

    /// <summary>What a step capturing this read takes as its type — and a warning when the path isn't there now; a
    /// path holding a variable is known only at run. With an <c>as &lt;type&gt;</c>, the read lands THAT type, so the
    /// capture takes it (not the path's reference type); the path is still read, so the absence warning still means
    /// something.</summary>
    public async Task<data.@this> Build()
    {
        // The `as <type>` is known at build whatever the path holds, so a capturing step takes that type carrier
        // whole, unopened. A literal path also publishes its reference type (no as-type) and is checked for absence
        // now; a variable path is known only at run, so no reference type and no absence check. A type a %variable%
        // holds is asked without stopping: one that isn't known now is the run's.
        var typed = await Type.Given() is { Success: true } && await Typed();
        return Path.HasVariable
            ? typed ? Type! : Context.Ok()
            : await Path.Use(async path =>
            {
                if (await path.Absence(Context) is { } why) await __action.Warn(why, Context);
                return typed ? Type! : await path.Expect(Context);
            });
    }
}
