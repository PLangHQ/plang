import Signing from './signing.js';

/** ECDSA over P-384, for a browser without Ed25519. A signature is its two numbers side by side, 96 bytes. */
export default class P384 extends Signing {
    readonly name = 'p384';
    protected readonly key = { name: 'ECDSA', namedCurve: 'P-384' };
    protected readonly algorithm = { name: 'ECDSA', hash: 'SHA-384' };
}
