import type Context from '../actor/context/this.js';
import type Reader from './item/kind/json/reader.js';
import JsonReader from './item/kind/json/reader.js';
import Null from './item/null/this.js';
import Source from './item/source.js';
import type Item from './item/this.js';
import type Writer from './item/wire/kind/plang/writer.js';

/** The class the values of a type are: it reads them, and makes one of a JavaScript value that is its own. */
export interface ItemClass {
    /** The type's name. */
    readonly type: string;

    /** The kind of the type it is the class of; none when it is the type's own. */
    readonly kind?: string;

    /** Whether a value of it is read as soon as it arrives. */
    readonly eager?: boolean;

    read(reader: Reader, type: Type): Item;

    /** The value of the type that says nothing; a type without one has null. */
    empty?(type: Type): Item;

    /** `raw` as a value of this type, or null when it isn't one. */
    create(raw: unknown, type: Type, context: Context): Item | null;
}

/** What a value is: a name, and perhaps a kind (a number's `long`, what a list is of). A kind is itself a type. */
export default class Type {
    readonly #item: ItemClass | null;

    constructor(readonly name: string, item: ItemClass | null, readonly kind: Type | null = null, readonly strict = false) {
        this.#item = item;
    }

    get isNull(): boolean { return this.name === 'null'; }

    /** This type, of `kind`. */
    kinded(kind: Type | string | null, strict = this.strict): Type {
        return new Type(this.name, this.#item, typeof kind === 'string' ? new Type(kind, null) : kind, strict);
    }

    /** A value of this type as it was written, read at the first ask (or now, when the type is eager). */
    open(raw: string, context: Context): Item {
        const source = new Source(raw, this);
        return this.#item?.eager ? source.read(context) : source;
    }

    /** The value of this type that `raw` says. */
    parse(raw: string, context: Context): Item {
        const reader = new JsonReader(raw, context);
        const item = this.read(reader);
        reader.end();
        return item;
    }

    /** The value `reader` stands at. */
    read(reader: Reader): Item {
        if (reader.null()) return this.#item?.empty?.(this) ?? new Null(this);
        if (this.#item === null) throw reader.refusal(`'${this.name}' is a kind, and no value is read as one`);
        return this.#item.read(reader, this);
    }

    /** `raw` as a value of this type, or null when it isn't one. */
    create(raw: unknown, context: Context): Item | null { return this.#item?.create(raw, this, context) ?? null; }

    /** Writes what it is: name, kind and strict. A kind with a kind of its own is written whole, any other as its name. */
    output(writer: Writer): void {
        writer.beginObject();
        writer.name('name'); writer.string(this.name);
        if (this.kind !== null) {
            writer.name('kind');
            if (this.kind.kind === null) writer.string(this.kind.name);
            else this.kind.output(writer);
        }
        if (this.strict) { writer.name('strict'); writer.bool(true); }
        writer.endObject();
    }
}
