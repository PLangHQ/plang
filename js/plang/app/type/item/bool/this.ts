import type Type from '../../this.js';
import type Reader from '../kind/json/reader.js';
import Item from '../this.js';
import type Writer from '../wire/kind/plang/writer.js';

export default class Bool extends Item {
    static readonly type = 'bool';

    readonly #is: boolean;

    constructor(is: boolean, type: Type) {
        super(type);
        this.#is = is;
    }

    static read(reader: Reader, type: Type): Bool { return new Bool(reader.bool(), type); }

    static create(raw: unknown, type: Type): Bool | null { return typeof raw === 'boolean' ? new Bool(raw, type) : null; }

    override get isTruthy(): boolean { return this.#is; }

    async letters(): Promise<string> { return this.#is ? 'true' : 'false'; }

    async output(writer: Writer): Promise<void> { writer.bool(this.#is); }
}
