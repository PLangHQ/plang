import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import Ed25519 from './ed25519.js';
import KeyPair from './keypair.js';
import P384 from './p384.js';
import type Signing from './signing.js';
import type { Row } from './signing.js';

/** The signing algorithms, the one to prefer first. */
export default class SigningList {
    readonly #signing: readonly Signing[] = [new Ed25519(), new P384()];

    /** A new key, of the first algorithm this browser has. */
    async generate(): Promise<Row> {
        if (!globalThis.isSecureContext)
            throw new AppException(new Error('a page signs only when it came over https (or from this machine)', 'InsecureContext', 400));
        for (const signing of this.#signing) {
            const row = await signing.generate();
            if (row !== null) return row;
        }
        throw new AppException(new Error('this browser has neither Ed25519 nor P-384', 'SigningUnavailable', 400));
    }

    /** The key `row` keeps. */
    open(row: Row): KeyPair {
        const signing = this.#signing.find(signing => signing.name === row.algorithm);
        if (!signing) throw new AppException(new Error(`there is no signing '${row.algorithm}'`, 'SigningUnavailable', 400));
        return new KeyPair(signing, row.publicKey, row.privateKey);
    }
}
