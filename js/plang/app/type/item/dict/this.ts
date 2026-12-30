import type Context from '../../../actor/context/this.js';
import type Data from '../../../data/this.js';
import type Type from '../../this.js';
import type Reader from '../kind/json/reader.js';
import Entry from '../serializer/json.js';
import Item from '../this.js';
import type Writer from '../wire/kind/plang/writer.js';

/** Entries by name, each a Data. A name is found whatever its case. */
export default class Dict extends Item {
    static readonly type = 'dict';

    readonly #entry: ReadonlyMap<string, Data>;

    constructor(entries: Iterable<Data>, type: Type) {
        super(type);
        this.#entry = new Map(Array.from(entries, entry => [entry.name.toLowerCase(), entry]));
    }

    static read(reader: Reader, type: Type): Dict {
        const entries: Data[] = [];
        reader.beginObject();
        for (let name = reader.nextName(); name !== null; name = reader.nextName()) entries.push(Entry.read(reader, name));
        return new Dict(entries, type);
    }

    /** A plain object is a dict; one of a class is something else. */
    static create(raw: unknown, type: Type, context: Context): Dict | null {
        if (typeof raw !== 'object' || raw === null) return null;
        const prototype: unknown = Object.getPrototypeOf(raw);
        if (prototype !== Object.prototype && prototype !== null) return null;
        return new Dict(Object.entries(raw).map(([name, value]) => Entry.create(name, value, context)), type);
    }

    /** The entry `name`, or null. */
    get(name: string): Data | null { return this.#entry.get(name.toLowerCase()) ?? null; }

    async letters(context: Context): Promise<string> {
        const words: string[] = [];
        for (const entry of this.#entry.values()) words.push(`${entry.name}: ${await (await entry.value()).letters(context)}`);
        return `{${words.join(', ')}}`;
    }

    async output(writer: Writer): Promise<void> {
        writer.beginObject();
        for (const entry of this.#entry.values()) {
            writer.name(entry.name);
            await entry.entry(writer);
        }
        writer.endObject();
    }
}
