import type Context from '../../actor/context/this.js';
import type Answer from '../../channel/answer/this.js';
import type Data from '../../data/this.js';
import type Error from '../../error/this.js';
import type ScreenWriter from '../../screen/writer.js';
import type Type from '../this.js';
import type Writer from './wire/kind/plang/writer.js';

/** A plang value, holding its type. It never changes: a change makes a new one. */
export default abstract class Item {
    constructor(readonly type: Type) { }

    /** The failure this value is, or null: only an error is one. */
    get error(): Error | null { return null; }

    /** What it is when asked yes or no. */
    get isTruthy(): boolean { return true; }

    /** The value itself, read when it wasn't yet. */
    async value(_context: Context): Promise<Item> { return this; }

    /** Its characters. */
    abstract letters(context: Context): Promise<string>;

    /** `data`, holding this value, arrived in `answer`: a value is shown where that says. It answers what came of it. */
    async land(data: Data, answer: Answer): Promise<Data> {
        await answer.land(data);
        return data;
    }

    /** What it looks like on the screen: its characters. */
    async show(writer: ScreenWriter): Promise<void> { writer.text(await this.letters(writer.context)); }

    /** Writes itself. */
    abstract output(writer: Writer): Promise<void>;
}
