import type Context from '../../../actor/context/this.js';
import Schema from '../../../data/schema/this.js';
import type Data from '../../../data/this.js';
import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import Identity from '../../../module/identity/type/identity.js';
import type KeyPair from '../../../module/signing/code/keypair.js';
import Type from '../../this.js';
import JsonReader from '../kind/json/reader.js';
import type Reader from '../kind/json/reader.js';
import Item from '../this.js';
import Writer from '../wire/kind/plang/writer.js';

/** What a signature says beside its bytes. */
interface Claim {
    readonly algorithm: string;
    readonly nonce: string;
    readonly created: string;
    readonly expires: string | null;
    readonly contract: readonly string[] | null;
    readonly hash: { readonly type: string; readonly value: string };
}

/**
 * A signature: who signed which Data, and when. It covers the Data's record as written, so it keeps those characters
 * and writes them again; one over another signature covers that one's layer. Its whole layout, what it is written as and what
 * its bytes are over, is in this file.
 */
export default class Signature extends Item {
    static readonly type = 'signature';

    readonly #claim: Claim;
    readonly #record: string;
    readonly #signature: string;

    /** `under`: the signature this one lies over, or null. */
    private constructor(claim: Claim, readonly identity: Identity, readonly data: Data, readonly under: Signature | null,
        record: string, signature: string) {
        super(new Type(Signature.type, Signature, new Type(claim.algorithm, null)));
        this.#claim = claim;
        this.#record = record;
        this.#signature = signature;
    }

    get algorithm(): string { return this.#claim.algorithm; }

    /** `data` as it is now, signed by `identity` with its key. `contract`: what it is signed for. */
    static async sign(data: Data, identity: Identity, key: KeyPair, contract: readonly string[] | null): Promise<Signature> {
        const writer = new Writer(data.context, 1);   // the record stands in the signature's own level
        await data.output(writer, true);
        const record = writer.text;
        const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(record));
        const claim: Claim = {
            algorithm: key.algorithm,
            nonce: crypto.randomUUID(),
            // as plang writes a time: seven decimals, and the offset
            created: new Date().toISOString().replace('Z', '0000+00:00'),
            expires: null,
            contract,
            hash: { type: 'sha256', value: Signature.#base64(digest) },
        };
        const bytes = await key.sign(Signature.#signed(claim, key.publicKey));
        return new Signature(claim, identity, data, null, record, Signature.#base64(bytes));
    }

    /** The bytes the key signs: what the signature claims, in a fixed order, each character escaped as plang's json writer does. */
    static #signed({ algorithm, nonce, created, expires, contract, hash }: Claim, identity: string): Uint8Array<ArrayBuffer> {
        const claims = JSON.stringify({ type: algorithm, nonce, created, expires, identity, contract: contract ?? [], hash });
        const hex = (character: string): string => '\\u' + character.charCodeAt(0).toString(16).toUpperCase().padStart(4, '0');
        // an escape json's own writer made stays, but for a quote and a control character, which plang writes in hex
        return new TextEncoder().encode(claims.replace(/\\u[0-9a-f]{4}|\\.|[^ -~]|[<>&'+`]/g, found =>
            found === '\\"' ? hex('"') : found.startsWith('\\u') ? '\\u' + found.slice(2).toUpperCase()
                : found.startsWith('\\') ? found : hex(found)));
    }

    static #base64(bytes: ArrayBuffer): string {
        return btoa(Array.from(new Uint8Array(bytes), byte => String.fromCharCode(byte)).join(''));
    }

    static create(): null { return null; }

    static read(reader: Reader): Signature { return Signature.layer(reader, ''); }

    /** The signature layer `reader` stands at. `name`: what whoever reads it calls the Data under it. */
    static layer(reader: Reader, name: string): Signature {
        let algorithm = '', nonce = '', created = '', identity = '', signature = '', record = '';
        let expires: string | null = null;
        let contract: string[] | null = null;
        const hash = { type: '', value: '' };

        reader.beginObject();
        for (let key = reader.nextName(); key !== null; key = reader.nextName()) {
            switch (key.toLowerCase()) {
                case 'type': algorithm = reader.string(); break;
                case 'nonce': nonce = reader.string(); break;
                case 'created': created = reader.string(); break;
                case 'expires': expires = reader.null() ? null : reader.string(); break;
                case 'identity': identity = reader.string(); break;
                case 'contract':
                    contract = [];
                    reader.beginArray();
                    while (reader.nextElement()) contract.push(reader.string());
                    break;
                case 'hash':
                    reader.beginObject();
                    for (let part = reader.nextName(); part !== null; part = reader.nextName()) {
                        if (part === 'type') hash.type = reader.string();
                        else if (part === 'value') hash.value = reader.string();
                        else reader.skip();
                    }
                    break;
                case 'signature': signature = reader.string(); break;
                case 'value':
                    // a second could put the signature over what it isn't over
                    if (record !== '')
                        throw new AppException(new Error('a signature is over one value, and here one holds two', 'SignatureInvalid', 400));
                    record = reader.slice();
                    break;
                default: reader.skip(); break;
            }
        }
        if (algorithm === '' || identity === '' || signature === '' || record === '' || hash.type === '')
            throw new AppException(new Error('a signature says its type, identity, hash, signature and value', 'SignatureInvalid', 400));
        const data = new Schema().read(new JsonReader(record, reader.context), name);
        return new Signature({ algorithm, nonce, created, expires, contract, hash }, Identity.create(identity), data, data.signature,
            record, signature);
    }

    async letters(context: Context): Promise<string> { return (await this.data.value()).letters(context); }

    async output(writer: Writer): Promise<void> {
        const { algorithm, nonce, created, expires, contract, hash } = this.#claim;
        writer.beginObject();
        writer.name('@schema'); writer.string('signature');
        writer.name('type'); writer.string(algorithm);
        writer.name('nonce'); writer.string(nonce);
        writer.name('created'); writer.string(created);
        if (expires !== null) { writer.name('expires'); writer.string(expires); }
        writer.name('identity'); writer.string(await this.identity.key());
        if (contract !== null) {
            writer.name('contract');
            writer.beginArray();
            for (const words of contract) writer.string(words);
            writer.endArray();
        }
        writer.name('hash');
        writer.beginObject();
        writer.name('type'); writer.string(hash.type);
        writer.name('value'); writer.string(hash.value);
        writer.endObject();
        writer.name('signature'); writer.string(this.#signature);
        writer.name('value'); writer.raw(this.#record);
        writer.endObject();
    }
}
