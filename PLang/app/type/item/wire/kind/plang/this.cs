using System.Text.Json;

namespace app.type.item.wire.kind.plang;

/// <summary>
/// plang's own format — <c>application/plang</c>: content that is a whole Data (its value, properties and
/// signature), not a value. The transport between plang actors and plang's own store.
///
/// <para>Encode signs a Data that crosses without a signature (with the asker's actor), then writes it in the
/// schema writer — a signature layer writes its own <c>@schema:&lt;kind&gt;</c> envelope, a plain Data the
/// <c>@schema:data</c> layer. Decode reads the whole Data back and verifies any signature it meets: a bad,
/// expired or wrong-key signature fails the read. The Out view counts a nonce once, and gives a message a window; a file
/// has none. The Store view (plang's own store) has neither: what is kept there presents the same nonce by design.
/// Sensitive values are not stripped here: plang's store rides this format to keep an identity.</para>
///
/// <para>The format also reads a value slot a <c>.pr</c> captured still encoded (<see cref="Read"/>).</para>
/// </summary>
public sealed class @this : global::app.type.kind.@this<global::app.type.item.wire.@this>
{
    public @this(global::app.type.@this owner) : base("plang", owner) { }

    public override System.Collections.Generic.IReadOnlyList<string> Mime => ["application/plang", "application/plang+json"];
    public override System.Collections.Generic.IReadOnlyList<string> Extension => [".plang"];
    public override bool Compressible => true;

    /// <summary>Its content is characters — json, one whole Data per line on a framed channel.</summary>
    public override bool IsText => true;

    public override async System.Threading.Tasks.Task<global::app.data.@this> Encode(System.IO.Stream stream,
        global::app.data.@this data, global::app.actor.context.@this context, global::app.View view,
        System.Text.Encoding? encoding = null, System.Threading.CancellationToken ct = default)
    {
        try
        {
            (data, view) = await view.Judge(data, context);
            // Sign-if-missing at the I/O boundary: a Data crossing in a real actor scope rides in ONE signature
            // layer; skipped with no actor (an internal write) or when it holds one already — a Data its owner signed
            // goes out with the layer it holds (changed after signing, it is refused where it arrives), never re-signed
            // here. What the wire signs is this write, not the Data it carries: a copy is signed, so the Data stays
            // unsigned, a later read of it changes no layer, and each send signs afresh, with its own nonce.
            if (context.Actor != null && data.Signature == null)
            {
                // signed by the identity the app signs as now, in the view being written: the verifier, re-hashing the
                // wire-reconstructed bag in the same view, gets matching bytes
                var copy = data.Copy();
                var signed = await (await context.App.actor.list.System.Identity(context))
                    .Use(identity => identity.Sign(copy, view, null, null, context));
                // A Data that should cross signed and couldn't be is the write's failure — never sent unsigned. A failed
                // result signs as itself, so what tells is the signature it holds.
                if (signed.Signature == null) return signed;
                data = signed;
            }
            await using var utf8 = new Utf8JsonWriter(stream);
            var writer = new Writer(utf8, view, context);
            try
            {
                if (data.Signature is { } layer)
                    await layer.Over(data).Output(writer);
                else
                    await data.Output(writer, layer: true);
            }
            // a write that stops halfway leaves nothing of the value in the stream
            catch { utf8.Reset(); throw; }
            await utf8.FlushAsync(ct);
            return context.Ok();
        }
        // a write that refused itself (a getter that threw, a type with no wire contract) is the encode's answer
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        // what the json writer itself refuses (System.Text.Json's own throw, which carries no Error)
        catch (JsonException ex)
        {
            return context.Error(new global::app.error.ServiceError(
                $"Plang serialize failed: {ex.Message}", "PlangSerializeError", 400) { Exception = ex });
        }
    }

    /// <summary>The whole Data the bytes are — reconstructed, holding the signature it arrived in, checked before it is
    /// answered; between actors (Out) a Data without a signature is refused. A Data carries its own facts, so a
    /// <paramref name="template"/> asks nothing of it; the <paramref name="origin"/> says how long its signature is good
    /// when its signer named no end, and so whether what the app encrypted for itself opens here.</summary>
    public override async System.Threading.Tasks.Task<global::app.data.@this> Decode(byte[] raw,
        global::app.actor.context.@this context, global::app.View view, string name = "",
        System.Threading.CancellationToken ct = default, global::app.type.item.template.kind.@this? template = null, global::app.type.item.path.@this? origin = null)
    {
        try
        {
            if (raw.Length == 0) return context.Ok();
            // The container IS a Data — the reconstruction itself, never an Ok around it, holding the signature it
            // arrived in.
            var read = new global::app.data.Wire(view, context: context) { Location = origin }.ReadBuffered(raw);
            if (read == null) return context.Ok();
            // The signature the read set is checked here, before the read answers: its hash, its signer, its time and,
            // arrived from another actor, its nonce. One that doesn't hold is the read's failure, and nothing is bound.
            if (read.Signature is { } signature && await signature.Check(read) is { } refused) return context.Error(refused);

            // Between actors (the Out view) a Data rides signed — this format signs every one it writes — so
            // content that arrives without a signature is refused. plang's own store (Store) keeps what it wrote.
            if (view == global::app.View.Out && read.Signature == null)
                return context.Error(new global::app.error.ServiceError(
                    "plang content arrived unsigned — between actors a Data rides signed", "UnsignedPlang", 403));
            // between actors a Data's name is no part of what crosses (not written, not signed): it is named by its
            // receiver, never by what the wire says
            if (view == global::app.View.Out) read.Name = name;
            return read.Encryption is { } encryption ? await Opened(read, encryption, view, context, origin) : read;
        }
        // what the bytes say a value is, refused by that value (a signature whose hash is of no kind), or a layer no
        // reader reads — the read's answer, its Error whole
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        // bytes the json reader itself refuses (System.Text.Json's own throw, which carries no Error)
        catch (JsonException ex)
        {
            return context.Error(new global::app.error.ServiceError(
                $"Plang deserialize failed: {ex.Message}", "PlangDeserializeError", 400) { Exception = ex });
        }
    }

    // What was read, an encrypted value whole, opened when it is one that the app closed for itself, kept where it was read from
    // (plang's own store, or a place a signature has no end in: a file, never a url or a message), under the signature of
    // the app or of one it trusts. The opened Data says what it came encrypted with. Anything else is answered as it was
    // read, whatever the reason: an encrypted value that stays closed is no failure, as the app may only be passing it on.
    private async System.Threading.Tasks.Task<global::app.data.@this> Opened(global::app.data.@this read,
        global::app.module.crypto.type.encryption.@this encryption, global::app.View view,
        global::app.actor.context.@this context, global::app.type.item.path.@this? origin)
    {
        if (read.Signature is not { } signature)
        {
            // a layer nobody signed is a value like any other
            read.Encryption = null;
            return read;
        }
        if (view != global::app.View.Store)
        {
            if (origin == null) return read;
            var window = origin.Window(await context.Setting.Get<global::app.module.signing.setting.@this>(), context);
            if (!window.Success || !window.Peek().IsNull) return read;
        }
        if (!await (await context.Setting.Get<global::app.module.crypto.setting.@this>()).IsTrusted(signature, context)) return read;

        var opened = await encryption.Decrypt(context);
        if (!opened.Success) return read;
        opened.Encryption = encryption;
        opened.Name = read.Name;
        return opened;
    }

    /// <summary>plang content proves itself at its read: its bytes are decoded once (the signature checked), the
    /// value left unopened, and a refusal is the read's error.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.error.@this?> Check(
        global::app.type.item.content.@this content, global::app.actor.context.@this context)
        => (await content.Decoded(context)).Error;

    /// <summary>
    /// A value slot a <c>.pr</c> captured still encoded, read into its plang type: the bytes are this format's
    /// json, so the type pulls itself off a json reader over them — the door a lazy wire materializes through.
    /// </summary>
    public global::app.type.item.@this Read(global::app.type.item.source source, global::app.View view,
        global::app.actor.context.@this context)
    {
        var type = source.Type;
        var kind = type.kind.IsEmpty ? null : type.kind.Name;
        var typeReader = view.Reader(type, kind, context);
        byte[] bytes = source.Raw as byte[] ?? System.Text.Encoding.UTF8.GetBytes(source.Raw.ToString() ?? "");
        var utf8 = new Utf8JsonReader(bytes);
        utf8.Read();
        var reader = new global::app.type.item.kind.json.Reader(utf8, view, context, source);
        return typeReader.Read(ref reader, kind);
    }
}
