import type Type from '../../this.js';
import type Reader from '../kind/json/reader.js';
import Item from '../this.js';
import type Writer from '../wire/kind/plang/writer.js';

export default class Text extends Item {
    static readonly type = 'text';

    readonly #characters: string;

    constructor(characters: string, type: Type) {
        super(type);
        this.#characters = characters;
    }

    static read(reader: Reader, type: Type): Text { return new Text(reader.string(), type); }

    static create(raw: unknown, type: Type): Text | null { return typeof raw === 'string' ? new Text(raw, type) : null; }

    override get isTruthy(): boolean { return this.#characters !== ''; }

    async letters(): Promise<string> { return this.#characters; }

    async output(writer: Writer): Promise<void> { writer.string(this.#characters); }
}
