/** What the store keeps of a key: the browser holds the private one, and gives out only the right to sign with it. */
export interface Row {
    readonly algorithm: string;
    readonly publicKey: string;
    readonly privateKey: CryptoKey;
}

/** One signing algorithm, by the browser's own code. */
export default abstract class Signing {
    /** The name a signature says it by. */
    abstract readonly name: string;

    protected abstract readonly key: AlgorithmIdentifier | EcKeyGenParams;
    protected abstract readonly algorithm: AlgorithmIdentifier | EcdsaParams;

    /** A new key, its private part never to be read out; null where the browser doesn't have the algorithm. */
    async generate(): Promise<Row | null> {
        try {
            const { publicKey, privateKey } = await crypto.subtle.generateKey(this.key, false, ['sign', 'verify']) as CryptoKeyPair;
            const bytes = new Uint8Array(await crypto.subtle.exportKey('raw', publicKey));
            const base64 = btoa(Array.from(bytes, byte => String.fromCharCode(byte)).join(''));
            // as plang writes a key: base64 that stands in a url as it is
            return { algorithm: this.name, privateKey, publicKey: base64.replaceAll('+', '-').replaceAll('/', '_').replace(/=+$/, '') };
        } catch (thrown) {
            if (thrown instanceof DOMException && thrown.name === 'NotSupportedError') return null;
            throw thrown;
        }
    }

    sign(bytes: Uint8Array<ArrayBuffer>, privateKey: CryptoKey): Promise<ArrayBuffer> {
        return crypto.subtle.sign(this.algorithm, privateKey, bytes);
    }
}
