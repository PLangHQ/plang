import type Context from '../../actor/context/this.js';
import AppException from '../../error/exception.js';
import Error from '../../error/this.js';
import ErrorType from '../../error/type.js';
import type App from '../../this.js';
import Html from '../code/kind/html/this.js';
import Code from '../code/this.js';
import Bool from '../item/bool/this.js';
import Call from '../item/call/this.js';
import Dict from '../item/dict/this.js';
import Element from '../item/element/this.js';
import Event from '../item/event/this.js';
import type Reader from '../item/kind/json/reader.js';
import List from '../item/list/this.js';
import Navigate from '../item/navigate/this.js';
import Null from '../item/null/this.js';
import Num from '../item/number/this.js';
import Signature from '../item/signature/this.js';
import Text from '../item/text/this.js';
import Item from '../item/this.js';
import Plang from '../item/wire/kind/plang/this.js';
import Type, { type ItemClass } from '../this.js';

// a type's class, beside its folder; a kind with a class of its own stands behind its type
const classes: readonly ItemClass[] = [Null, Text, Num, Bool, List, Dict, Signature, Code, Html, Call, Element, Event, Navigate, Error];

/** The app's types, each made at its first ask. */
export default class TypeList {
    readonly #app: App;
    readonly #type = new Map<string, Type>();
    #plang: Plang | null = null;
    #error: ErrorType | null = null;

    constructor(app: App) { this.#app = app; }

    /** The type of every error: what is bound on it runs for each. */
    get error(): ErrorType { return this.#error ??= new ErrorType(this.#app.actor.user.event); }

    /** plang's own format: what crosses between browser and server. */
    get plang(): Plang { return this.#plang ??= new Plang(); }

    /** The type `name`. One there is no folder for is refused, naming it. */
    get(name: string): Type {
        const key = name.toLowerCase();
        let type = this.#type.get(key);
        if (type) return type;
        const item = classes.find(item => item.type === key);
        if (!item) throw new AppException(new Error(`there is no type '${name}'`, 'UnknownType', 400));
        this.#type.set(key, type = new Type(key, item));
        return type;
    }

    /** The type `reader` stands at: `{name, kind?, strict?}`. */
    read(reader: Reader): Type {
        const { name, kind, strict } = this.#identity(reader);
        const type = this.get(name);
        const item = kind && classes.find(item => item.type === type.name && item.kind === kind.name);
        return item ? new Type(type.name, item, kind, strict) : type.kinded(kind, strict);
    }

    /** `raw` as a plang value: itself when it is one, else a value of the first type that takes it. */
    create(raw: unknown, context: Context): Item {
        if (raw instanceof Item) return raw;
        for (const item of classes) {
            const value = this.get(item.type).create(raw, context);
            if (value !== null) return value;
        }
        throw new AppException(new Error(`no type is made from ${Object.prototype.toString.call(raw)}`, 'CreateItemDeclined', 400));
    }

    // a type as it is written; its kind is a name, or a type written whole
    #identity(reader: Reader): { name: string; kind: Type | null; strict: boolean } {
        let name = '', strict = false;
        let kind: Type | null = null;
        reader.beginObject();
        for (let key = reader.nextName(); key !== null; key = reader.nextName()) {
            switch (key.toLowerCase()) {
                case 'name': name = reader.string(); break;
                case 'kind': kind = reader.null() ? null : this.#kind(reader); break;
                case 'strict': strict = reader.bool(); break;
                default: reader.skip(); break;
            }
        }
        if (name === '') throw reader.refusal('a type says its name');
        return { name, kind, strict };
    }

    #kind(reader: Reader): Type {
        if (reader.token() === 'text') return new Type(reader.string(), null);
        const { name, kind, strict } = this.#identity(reader);
        return new Type(name, null, kind, strict);
    }
}
