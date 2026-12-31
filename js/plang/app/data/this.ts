import type Context from '../actor/context/this.js';
import AppException from '../error/exception.js';
import Error from '../error/this.js';
import type Item from '../type/item/this.js';
import PropertyList from '../type/item/property/list/this.js';
import type ScreenWriter from '../screen/writer.js';
import type Answer from '../channel/answer/this.js';
import type Signature from '../type/item/signature/this.js';
import type Writer from '../type/item/wire/kind/plang/writer.js';
import type Type from '../type/this.js';

/** What everything in plang moves as: a name, a type, a value, the value's properties and its signature. */
export default class Data {
    #item: Item;
    #property: PropertyList | null;

    #signature: Signature | null = null;

    constructor(readonly name: string, item: Item, readonly context: Context, property: PropertyList | null = null) {
        this.#item = item;
        this.#property = property;
    }

    /** The signature it holds, or null. One of another Data is refused: a signature is written with the record it covers. */
    get signature(): Signature | null { return this.#signature; }
    set signature(signature: Signature | null) {
        if (signature !== null && signature.data !== this)
            throw new AppException(new Error('a signature is of the Data it signed, and no other', 'SignatureOfAnother', 400));
        this.#signature = signature;
    }

    get type(): Type { return this.#item.type; }

    /** Why it failed, or null. */
    get error(): Error | null { return this.#item.error; }
    get success(): boolean { return this.error === null; }

    /** What was added to the value, each a Data under its name. */
    get property(): PropertyList { return this.#property ??= new PropertyList(); }
    get hasProperty(): boolean { return this.#property !== null && !this.#property.isEmpty; }

    /** The value, read by its type at the first ask. One that can't be read fails the Data; a failed Data's value is null. */
    async value(): Promise<Item> {
        try { this.#item = await this.#item.value(this.context); }
        catch (thrown) { this.fail(Error.from(thrown)); }
        return this.success ? this.#item : this.context.app.type.create(null, this.context);
    }

    /** Its value, or null when that is null. One that can't be read is thrown: for whoever can't go on without it. */
    async item(): Promise<Item | null> {
        const value = await this.value();
        if (this.error) throw new AppException(this.error);
        return value.type.isNull ? null : value;
    }

    /** This Data failed with `error`. */
    fail(error: Error): void { this.#item = error; }

    /** Another Data of the same value and properties, holding no signature. */
    copy(): Data { return new Data(this.name, this.#item, this.context, this.#property); }

    /** It arrived in `answer`: its value does what it is for, and answers what came of it. */
    async land(answer: Answer): Promise<Data> {
        const value = await this.value();
        return (this.error ?? value).land(this, answer);
    }

    /** Shows its value on the screen; a failed Data shows why. */
    async show(writer: ScreenWriter): Promise<void> {
        const value = await this.value();
        await (this.error ?? value).show(writer);
    }

    /** Writes itself: its type, value and property. `layer`: it begins a layer of plang's format. */
    async output(writer: Writer, layer = false): Promise<void> {
        writer.beginRecord(this, layer);
        await this.#item.output(writer);
        await writer.endRecord(this);
    }

    /** Writes itself as what a dict or a list holds. A null that says nothing more is the bare token: a record with no type
     *  would be read back as a dict. */
    async entry(writer: Writer): Promise<void> {
        if (this.type.isNull && !this.hasProperty) writer.null();
        else await this.output(writer);
    }
}
