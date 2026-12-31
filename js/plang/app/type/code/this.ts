import type Reader from '../item/kind/json/reader.js';
import Item from '../item/this.js';
import type Writer from '../item/wire/kind/plang/writer.js';
import type Type from '../this.js';
import Html from './kind/html/this.js';

/** Source text of a language, which is its kind. Shown, it is its characters; html is a page's own, and is shown as html. */
export default class Code extends Item {
    static readonly type = 'code';

    readonly #source: string;

    constructor(source: string, type: Type) {
        super(type);
        this.#source = source;
    }

    static read(reader: Reader, type: Type): Item {
        const source = reader.string();
        return type.kind?.name === Html.kind ? new Html(source, type) : new Code(source, type);
    }

    static create(): null { return null; }

    async letters(): Promise<string> { return this.#source; }

    async output(writer: Writer): Promise<void> { writer.string(this.#source); }
}
