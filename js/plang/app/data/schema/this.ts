import AppException from '../../error/exception.js';
import Error from '../../error/this.js';
import type Reader from '../../type/item/kind/json/reader.js';
import DataReader from '../reader/this.js';
import type Data from '../this.js';
import SignatureReader from './signature.js';

/** Reads one layer of plang's format. */
interface SchemaReader {
    /** The `@schema` it reads. */
    readonly schema: string;
    read(reader: Reader, name: string): Data;
}

/** The layers plang.js reads, each found by its `@schema`. */
export default class Schema {
    readonly #reader = new Map<string, SchemaReader>(
        [new DataReader(), new SignatureReader()].map(reader => [reader.schema, reader]));

    /** The whole Data `reader` stands at, named by whoever reads it. `@schema` is written first; a record that says none is data. */
    read(reader: Reader, name = ''): Data {
        const first = reader.fork();
        first.beginObject();
        const schema = first.nextName() === '@schema' ? first.string() : 'data';
        const layer = this.#reader.get(schema);
        if (!layer) throw new AppException(new Error(`no reader for @schema '${schema}'`, 'UnknownSchema', 400));
        return layer.read(reader, name);
    }
}
