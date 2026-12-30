import type Type from '../../this.js';
import Item from '../this.js';
import type Writer from '../wire/kind/plang/writer.js';

/** Null, of the type it is the null of. */
export default class Null extends Item {
    static readonly type = 'null';

    static read(_reader: unknown, type: Type): Null { return new Null(type); }

    static create(raw: unknown, type: Type): Item | null {
        if (raw instanceof Item) return raw;
        return raw === null || raw === undefined ? new Null(type) : null;
    }

    async letters(): Promise<string> { return 'null'; }

    async output(writer: Writer): Promise<void> { writer.null(); }
}
