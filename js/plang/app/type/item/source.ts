import type Context from '../../actor/context/this.js';
import type Type from '../this.js';
import Item from './this.js';
import type Writer from './wire/kind/plang/writer.js';

/** A value nobody has read yet, as it was written: written again, it is the same characters. */
export default class Source extends Item {
    constructor(readonly raw: string, type: Type) { super(type); }

    /** The value it says, read by its type. */
    read(context: Context): Item { return this.type.parse(this.raw, context); }

    override async value(context: Context): Promise<Item> { return this.read(context); }

    async letters(context: Context): Promise<string> { return this.read(context).letters(context); }

    async output(writer: Writer): Promise<void> { writer.raw(this.raw); }
}
