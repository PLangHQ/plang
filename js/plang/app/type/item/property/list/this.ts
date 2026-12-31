import Schema from '../../../../data/schema/this.js';
import type Data from '../../../../data/this.js';
import type Reader from '../../kind/json/reader.js';
import type Writer from '../../wire/kind/plang/writer.js';

/** What was added to a value, each a Data under its name, written as its whole record (one that arrives may be signed). A name is found whatever its case. */
export default class PropertyList {
    readonly #property = new Map<string, Data>();

    get isEmpty(): boolean { return this.#property.size === 0; }

    /** The property `name`, or null. */
    get(name: string): Data | null { return this.#property.get(name.toLowerCase()) ?? null; }

    /** Every property, in the order they were written. */
    get list(): readonly Data[] { return [...this.#property.values()]; }

    /** A bare null is a property that is not there: a null one is a record that says so. */
    static read(reader: Reader): PropertyList {
        const list = new PropertyList();
        if (reader.null()) return list;
        const property = new Schema();
        reader.beginObject();
        for (let name = reader.nextName(); name !== null; name = reader.nextName())
            if (!reader.null()) list.#property.set(name.toLowerCase(), property.read(reader, name));
        return list;
    }

    async output(writer: Writer): Promise<void> {
        writer.beginObject();
        for (const property of this.list) {
            writer.name(property.name);
            await property.output(writer);
        }
        writer.endObject();
    }
}
