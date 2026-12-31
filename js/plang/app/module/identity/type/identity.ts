import type Data from '../../../data/this.js';
import Error from '../../../error/this.js';
import type Store from '../../../store/this.js';
import Signature from '../../../type/item/signature/this.js';
import type KeyPair from '../../signing/code/keypair.js';
import SigningList from '../../signing/code/list.js';
import type { Row } from '../../signing/code/signing.js';

/** Who somebody is: their public key. The user's also signs. */
export default class Identity {
    readonly #store: Store | null;
    readonly #publicKey: string;
    #pending: Promise<KeyPair> | null = null;

    private constructor(publicKey: string, store: Store | null) {
        this.#publicKey = publicKey;
        this.#store = store;
    }

    /** Somebody by their public key: known, and unable to sign here. */
    static create(publicKey: string): Identity { return new Identity(publicKey, null); }

    /** The one whose key `store` keeps, made there at the first need. */
    static of(store: Store): Identity { return new Identity('', store); }

    /** The public key. */
    async key(): Promise<string> { return this.#store === null ? this.#publicKey : (await this.#keyPair(this.#store)).publicKey; }

    /** `data`, signed: it holds the signature. `contracts`: what it is signed for. A signing that fails answers why. */
    async sign(data: Data, contracts: readonly string[] | null = null): Promise<Data> {
        try {
            if (this.#store === null)
                return data.context.error(new Error(`the identity ${this.#publicKey} has no private key here`, 'NoPrivateKey', 404));
            data.signature = await Signature.sign(data, this, await this.#keyPair(this.#store), contracts);
            return data;
        }
        catch (thrown) { return data.context.error(Error.from(thrown)); }
    }

    // all who ask at once wait for one key; an ask that fails is no answer to the next
    #keyPair(store: Store): Promise<KeyPair> {
        return this.#pending ??= Identity.#load(store).catch((thrown: unknown) => {
            this.#pending = null;
            throw thrown;
        });
    }

    static async #load(store: Store): Promise<KeyPair> {
        const signing = new SigningList();
        const row = await store.get<Row>('identity', 'user')
            ?? await store.add<Row>('identity', 'user', await signing.generate());
        return signing.open(row);
    }
}
