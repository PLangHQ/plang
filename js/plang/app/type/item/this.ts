import type Context from '../../actor/context/this.js';
import type Error from '../../error/this.js';
import type Type from '../this.js';
import type Writer from './wire/kind/plang/writer.js';

/** A plang value, holding its type. It never changes: a change makes a new one. */
export default abstract class Item {
    constructor(readonly type: Type) { }

    /** The failure this value is, or null: only an error is one. */
    get error(): Error | null { return null; }

    /** The value itself, read when it wasn't yet. */
    async value(_context: Context): Promise<Item> { return this; }

    /** Its characters. */
    abstract letters(context: Context): Promise<string>;

    /** Writes itself. */
    abstract output(writer: Writer): Promise<void>;
}
