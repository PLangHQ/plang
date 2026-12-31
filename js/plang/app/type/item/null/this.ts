import type Data from '../../../data/this.js';
import type Type from '../../this.js';
import Item from '../this.js';
import type Writer from '../wire/kind/plang/writer.js';

/** Null, of the type it is the null of. */
export default class Null extends Item {
    static readonly type = 'null';

    static read(_reader: unknown, type: Type): Null { return new Null(type); }

    static create(raw: unknown, type: Type): Null | null {
        return raw === null || raw === undefined ? new Null(type) : null;
    }

    /** Nothing arrived, so nothing on the page changes. */
    override async land(data: Data): Promise<Data> { return data; }

    override async show(): Promise<void> { }

    override get isTruthy(): boolean { return false; }

    async letters(): Promise<string> { return 'null'; }

    async output(writer: Writer): Promise<void> { writer.null(); }
}
