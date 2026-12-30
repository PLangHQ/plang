import type Signing from './signing.js';

/** A key and the algorithm it signs with. The private key can't be read out: the browser signs with it. */
export default class KeyPair {
    readonly #signing: Signing;
    readonly #privateKey: CryptoKey;

    constructor(signing: Signing, readonly publicKey: string, privateKey: CryptoKey) {
        this.#signing = signing;
        this.#privateKey = privateKey;
    }

    get algorithm(): string { return this.#signing.name; }

    sign(bytes: Uint8Array<ArrayBuffer>): Promise<ArrayBuffer> { return this.#signing.sign(bytes, this.#privateKey); }
}
