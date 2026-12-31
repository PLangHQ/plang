import type Context from '../../../actor/context/this.js';
import DataReader from '../../../data/reader/this.js';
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
    readonly contracts: readonly string[] | null;
    readonly hash: { readonly type: string; readonly value: string };
}

/**
 * A signature: who signed which Data, and when. It covers the Data's record as written, so it keeps those characters and writes
 * them again. Its whole layout, what it is written as and what its bytes are over, is in this file.
 */
export default class Signature extends Item {
    static readonly type = 'signature';

    readonly #claim: Claim;
    readonly #record: string;
    readonly #signature: string;

    private constructor(claim: Claim, readonly identity: Identity, readonly data: Data, record: string, signature: string) {
        super(new Type(Signature.type, Signature, new Type(claim.algorithm, null)));
        this.#claim = claim;
        this.#record = record;
        this.#signature = signature;
    }

    get algorithm(): string { return this.#claim.algorithm; }

    /** `data` as it is now, signed by `identity` with its key. `contracts`: what it is signed for. */
    static async sign(data: Data, identity: Identity, key: KeyPair, contracts: readonly string[] | null): Promise<Signature> {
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
            contracts,
            hash: { type: 'sha256', value: Signature.#base64(digest) },
        };
        const bytes = await key.sign(Signature.#signed(claim, key.publicKey));
        return new Signature(claim, identity, data, record, Signature.#base64(bytes));
    }

    /** The bytes the key signs: what the signature claims, in a fixed order, as plang writes them ('+' escaped). */
    static #signed({ algorithm, nonce, created, expires, contracts, hash }: Claim, identity: string): Uint8Array<ArrayBuffer> {
        const claims = JSON.stringify({ type: algorithm, nonce, created, expires, identity, contracts: contracts ?? [], hash });
        return new TextEncoder().encode(claims.replaceAll('+', '\\u002B'));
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
        let contracts: string[] | null = null;
        const hash = { type: '', value: '' };

        reader.beginObject();
        for (let key = reader.nextName(); key !== null; key = reader.nextName()) {
            switch (key.toLowerCase()) {
                case 'type': algorithm = reader.string(); break;
                case 'nonce': nonce = reader.string(); break;
                case 'created': created = reader.string(); break;
                case 'expires': expires = reader.null() ? null : reader.string(); break;
                case 'identity': identity = reader.string(); break;
                case 'contracts':
                    contracts = [];
                    reader.beginArray();
                    while (reader.nextElement()) contracts.push(reader.string());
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
                case 'value': record = reader.slice(); break;
                default: reader.skip(); break;
            }
        }
        if (algorithm === '' || identity === '' || signature === '' || record === '' || hash.type === '')
            throw new AppException(new Error('a signature says its type, identity, hash, signature and value', 'SignatureInvalid', 400));
        const data = new DataReader().read(new JsonReader(record, reader.context), name);
        return new Signature({ algorithm, nonce, created, expires, contracts, hash }, Identity.create(identity), data, record, signature);
    }

    async letters(context: Context): Promise<string> { return (await this.data.value()).letters(context); }

    async output(writer: Writer): Promise<void> {
        const { algorithm, nonce, created, expires, contracts, hash } = this.#claim;
        writer.beginObject();
        writer.name('@schema'); writer.string('signature');
        writer.name('type'); writer.string(algorithm);
        writer.name('nonce'); writer.string(nonce);
        writer.name('created'); writer.string(created);
        if (expires !== null) { writer.name('expires'); writer.string(expires); }
        writer.name('identity'); writer.string(await this.identity.key());
        if (contracts !== null) {
            writer.name('contracts');
            writer.beginArray();
            for (const contract of contracts) writer.string(contract);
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
