import type Context from '../../../actor/context/this.js';
import Schema from '../../../data/schema/this.js';
import Data from '../../../data/this.js';
import type Reader from '../kind/json/reader.js';

/** What a dict or a list holds: a record that says its type, in its signature's layer or not, or a bare value whose token is its type. */
export default class Entry {
    /** The entry `reader` stands at, named `name`. */
    static read(reader: Reader, name: string): Data {
        if (Entry.#isRecord(reader)) return new Schema().read(reader, name);
        const type = reader.context.app.type.get(reader.token());
        return new Data(name, type.open(reader.slice(), reader.context), reader.context);
    }

    /** The entry a JavaScript value makes. */
    static create(name: string, raw: unknown, context: Context): Data {
        return new Data(name, context.app.type.create(raw, context), context);
    }

    // an object marked as a layer of plang's format, whose mark is no dict's key, or one that has a type (an object with a name) and a
    // value; any other is a dict
    static #isRecord(reader: Reader): boolean {
        if (reader.token() !== 'dict') return false;
        const record = reader.fork();
        let isTyped = false, isValued = false;
        record.beginObject();
        for (let name = record.nextName(); name !== null; name = record.nextName()) {
            if (name === '@schema') return true;
            if (name === 'type' && record.token() === 'dict') isTyped = Entry.#hasName(record.fork());
            if (name === 'value') isValued = true;
            record.skip();
        }
        return isTyped && isValued;
    }

    static #hasName(reader: Reader): boolean {
        reader.beginObject();
        for (let name = reader.nextName(); name !== null; name = reader.nextName()) {
            if (name === 'name') return true;
            reader.skip();
        }
        return false;
    }
}
