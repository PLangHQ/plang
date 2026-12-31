using System.Text.Json;

namespace app.type.item.wire.kind.plang;

/// <summary>
/// plang's own format — <c>application/plang</c>: content that is a whole Data (its value and signature, and in
/// plang's own store its properties), not a value. The transport between plang actors and plang's own store.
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
            // What the app sends is signed by the app at the I/O boundary, over those on the data, and so is the app's own
            // record of what it keeps; a row signed for plang's store stays under its signature. Skipped with no actor (an
            // internal write). What the wire signs is this write, not the Data it carries: a copy is signed, so the Data stays
            // as it was, a later read of it changes no layer, and each send signs afresh, with its own nonce.
            var signature = data.Signature;
            if (context.Actor != null && signature?.Stays(data, view) != true)
            {
                // signed by the identity the app signs as now, in the view being written
                var copy = data.Copy();
                var signed = await (await context.App.actor.list.System.Identity(context))
                    .Use(identity => identity.Send(copy, view, context));
                // A Data that should cross signed and couldn't be is the write's failure — never sent unsigned. A failed
                // result signs as itself, so what tells is the signature it holds.
                if (signed.Signature == null) return signed;
                (data, signature) = (signed, signed.Signature);
            }
            await using var utf8 = new Utf8JsonWriter(stream, new JsonWriterOptions { MaxDepth = signature?.Depth ?? 0 });
            var writer = new Writer(utf8, view, context);
            try
            {
                if (signature == null) await data.Output(writer, layer: true);
                // a dump shows the data as it is, each secret masked, and is no bytes anybody signed
                else if (ReferenceEquals(view, global::app.View.Debug)) await signature.Outermost.Output(writer);
                else await signature.Outermost.Signed(writer);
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
            var arrival = new global::app.type.item.signature.@this.Arrival(view, origin);
            var read = new global::app.data.Wire(view, context: context) { Arrival = arrival }.ReadBuffered(raw);
            if (read == null) return context.Ok();
            // a closed value kept with what is about it is written in a record, and is closed as one that is its layer is
            if (read.HasProperties && read.Type?.Name == global::app.module.crypto.type.encryption.@this.Schema
                && await read.Value() is global::app.module.crypto.type.encryption.@this closed) read.Encryption = closed;
            // The signatures the read set are checked here, before the read answers: their hashes, their signers, their
            // times and, arrived from another actor, their nonces. One that doesn't hold is the read's failure, and nothing
            // is bound.
            if (read.Signature is { } signature && await signature.Check(read) is { } refused) return context.Error(refused);
            // what is about the value is believed where the app itself wrote it: in its own store, and in a file its own
            // signature is on
            if (read.Signature is { IsInRecord: true } signatures
                && (view != global::app.View.Out || !await arrival.Sent(context)
                    && await (await context.Setting.Get<global::app.module.signing.setting.@this>()).IsOwn(signatures.Sender!, context))
                && await signatures.About(read) is { } lost) return context.Error(lost);

            // Between actors (the Out view) a Data rides signed — this format signs every one it writes — so
            // content that arrives without a signature is refused. plang's own store (Store) keeps what it wrote.
            if (view == global::app.View.Out && read.Sender == null)
                return context.Error(new global::app.error.ServiceError(
                    "plang content arrived unsigned — between actors a Data rides signed", "UnsignedPlang", 403));
            // between actors a Data's name is no part of what crosses (not written, not signed): it is named by its
            // receiver, never by what the wire says
            if (view == global::app.View.Out) read.Name = name;
            // only a value that is closed is opened: beside one that isn't, what it came encrypted with is under no signature
            return read.Encryption is { } encryption && ReferenceEquals(encryption, read.Peek())
                ? await Opened(read, encryption, arrival, context) : read;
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

    // What was read, an encrypted value whole, opened when the value says it opens by itself here: by who sent and signed it
    // closed, and whether it was sent or read from where it is kept. The opened Data says what it came encrypted with and
    // who sent it, and holds who signed what was in it. One sent that opened, and is past the end a signer named, is an
    // error, as a message never encrypted is. Anything else is answered as it was read, whatever the reason: an encrypted value
    // that stays closed is no failure, as the app may only be passing it on.
    private async System.Threading.Tasks.Task<global::app.data.@this> Opened(global::app.data.@this read,
        global::app.module.crypto.type.encryption.@this encryption, global::app.type.item.signature.@this.Arrival arrival,
        global::app.actor.context.@this context)
    {
        if (read.Signature == null)
        {
            // a layer nobody signed is a value like any other
            read.Encryption = null;
            return read;
        }
        var sent = await arrival.Sent(context);
        if (!await encryption.Opens(read, sent)) return read;

        var opened = await encryption.Decrypt(context);
        if (!opened.Success) return read;
        // of what was sent, the signatures inside are good now. The refusal holds what was opened, so the read's own error
        // says the same over the value still encrypted
        if (sent && opened.Signature!.Top.Due(opened) is { } refused)
        {
            var closed = read.Copy();
            closed.Signature = null;
            return context.Error(new global::app.error.@this(refused.Message, refused.Key, refused.Status)
            {
                Data = new global::app.data.@this<global::app.type.item.list.@this>("",
                    new global::app.type.item.list.@this([closed], context.App.type.list["list"]), context: context)
            });
        }
        opened.Signature = new global::app.type.item.signature.list.@this(opened.Signature!.Top, read.Sender);
        // what it holds may be closed itself: that one says how it still is
        opened.Encryption ??= encryption;
        opened.Name = read.Name;
        // what was about the closed value is about what was in it
        foreach (var (name, property) in read.HasProperties ? read.Properties : []) opened.Properties[name] = property;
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
