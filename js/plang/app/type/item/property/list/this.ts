import type Data from '../../../../data/this.js';
import type Reader from '../../kind/json/reader.js';
import Entry from '../../serializer/json.js';
import type Writer from '../../wire/kind/plang/writer.js';

/** What was added to a value, each a Data under its name. A name is found whatever its case. */
export default class PropertyList {
    readonly #property = new Map<string, Data>();

    get isEmpty(): boolean { return this.#property.size === 0; }

    /** The property `name`, or null. */
    get(name: string): Data | null { return this.#property.get(name.toLowerCase()) ?? null; }

    static read(reader: Reader): PropertyList {
        const list = new PropertyList();
        if (reader.null()) return list;
        reader.beginObject();
        for (let name = reader.nextName(); name !== null; name = reader.nextName())
            list.#property.set(name.toLowerCase(), Entry.read(reader, name));
        return list;
    }

    async output(writer: Writer): Promise<void> {
        writer.beginObject();
        for (const property of this.#property.values()) {
            writer.name(property.name);
            await property.entry(writer);
        }
        writer.endObject();
    }
}
