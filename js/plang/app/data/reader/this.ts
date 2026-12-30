import type Reader from '../../type/item/kind/json/reader.js';
import PropertyList from '../../type/item/property/list/this.js';
import type Type from '../../type/this.js';
import Data from '../this.js';

/** Reads the `data` layer: a record of type, value and property. The value is kept as it was written, for its type to read
 *  at the first ask. */
export default class DataReader {
    readonly schema = 'data';

    /** The record `reader` stands at, as a Data named by whoever reads it: the name on the wire is never taken. */
    read(reader: Reader, name = ''): Data {
        const types = reader.context.app.type;
        let type: Type | null = null;
        let raw: string | null = null;
        let property: PropertyList | null = null;

        reader.beginObject();
        for (let key = reader.nextName(); key !== null; key = reader.nextName()) {
            switch (key.toLowerCase()) {
                case '@schema':
                    if (reader.string() !== this.schema) throw reader.refusal('a value is a record of the data layer');
                    break;
                case 'type': type = reader.null() ? null : types.read(reader); break;
                case 'value': raw = reader.slice(); break;
                case 'property': property = PropertyList.read(reader); break;
                default: reader.skip(); break;   // properties among them: neither signed nor sent on
            }
        }
        if (type === null && raw !== null && raw !== 'null') throw reader.refusal('a value has no type: every value says its type');
        type ??= types.get('null');
        return new Data(name, type.open(raw ?? 'null', reader.context), reader.context, property);
    }
}
