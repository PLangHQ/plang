import type Reader from '../item/kind/json/reader.js';
import Item from '../item/this.js';
import type Writer from '../item/wire/kind/plang/writer.js';
import type Type from '../this.js';

/** Source text of a language, which is its kind. Shown, it is its characters; a kind that looks different is a class of its own. */
export default class Code extends Item {
    static readonly type = 'code';

    readonly #source: string;

    constructor(source: string, type: Type) {
        super(type);
        this.#source = source;
    }

    static read(reader: Reader, type: Type): Item { return new this(reader.string(), type); }

    static create(): null { return null; }

    async letters(): Promise<string> { return this.#source; }

    async output(writer: Writer): Promise<void> { writer.string(this.#source); }
}
