import Signing from './signing.js';

export default class Ed25519 extends Signing {
    readonly name = 'ed25519';
    protected readonly key = 'Ed25519';
    protected readonly algorithm = 'Ed25519';
}
