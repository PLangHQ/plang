import type Context from '../../../actor/context/this.js';
import type Data from '../../../data/this.js';
import type Type from '../../this.js';
import type Reader from '../kind/json/reader.js';
import Entry from '../serializer/json.js';
import Item from '../this.js';
import type Writer from '../wire/kind/plang/writer.js';

/** Elements in order, each a Data. */
export default class List extends Item {
    static readonly type = 'list';

    readonly #element: readonly Data[];

    constructor(elements: readonly Data[], type: Type) {
        super(type);
        this.#element = elements;
    }

    static read(reader: Reader, type: Type): List {
        const elements: Data[] = [];
        reader.beginArray();
        while (reader.nextElement()) elements.push(Entry.read(reader, ''));
        return new List(elements, type);
    }

    static create(raw: unknown, type: Type, context: Context): List | null {
        return Array.isArray(raw) ? new List(raw.map(value => Entry.create('', value, context)), type) : null;
    }

    /** Every element, in order. */
    get list(): readonly Data[] { return this.#element; }

    /** The element at `index`, or null. */
    at(index: number): Data | null { return this.#element[index] ?? null; }

    override get isTruthy(): boolean { return this.#element.length > 0; }

    async letters(context: Context): Promise<string> {
        const words: string[] = [];
        for (const element of this.#element) words.push(await (await element.value()).letters(context));
        return `[${words.join(', ')}]`;
    }

    async output(writer: Writer): Promise<void> {
        writer.beginArray();
        for (const element of this.#element) await element.entry(writer);
        writer.endArray();
    }
}
