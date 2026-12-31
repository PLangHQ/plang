import type Reader from '../../type/item/kind/json/reader.js';
import Signature from '../../type/item/signature/this.js';
import type Data from '../this.js';

/** Reads the `signature` layer: the Data under it, holding the signature. Nothing is verified here. */
export default class SignatureReader {
    readonly schema = 'signature';

    read(reader: Reader, name: string): Data {
        const signature = Signature.read(reader, null, name);
        signature.data.signature = signature;
        return signature.data;
    }
}
