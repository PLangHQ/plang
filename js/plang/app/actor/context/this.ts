import Data from '../../data/this.js';
import Error from '../../error/this.js';
import type App from '../../this.js';
import type Actor from '../this.js';

/** What a thing reaches everything else through: its actor and the app. A Data is born from one. */
export default class Context {
    constructor(readonly actor: Actor) { }

    get app(): App { return this.actor.app; }

    /** A Data of `value`: a plang value, or a JavaScript one (a string, number, bigint, boolean, null, object or array).
     *  One that no type takes is a Data holding why. */
    ok(value?: unknown): Data {
        try { return new Data('', this.app.type.create(value, this), this); }
        catch (thrown) { return this.error(Error.from(thrown)); }
    }

    /** A Data that failed with `error`. */
    error(error: Error): Data { return new Data('', error, this); }
}
