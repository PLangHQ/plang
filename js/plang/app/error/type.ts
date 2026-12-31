import type { Bindable } from '../event/this.js';
import type EventList from '../event/list/this.js';
import ErrorOn from '../event/on/error/this.js';
import Type from '../type/this.js';
import Error from './this.js';

/** The type `error` as the app has it: what is bound on it runs for every error. */
export default class ErrorType extends Type implements Bindable {
    readonly #event: EventList;

    constructor(event: EventList) {
        super(Error.type, Error);
        this.#event = event;
    }

    /** The moments of every error: `show`, before it is put on the page and after. */
    get on(): { readonly show: ErrorOn } { return { show: new ErrorOn(this, 'show', this.#event) }; }

    has(item: object): boolean { return item instanceof ErrorType; }
}
