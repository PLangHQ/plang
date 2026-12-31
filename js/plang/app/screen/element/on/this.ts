import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import type EventList from '../../../event/list/this.js';
import DataOn from '../../../event/on/data/this.js';
import type { Bindable } from '../../../event/this.js';

/** The moments of an element. */
export default class ElementOn {
    /** A click on it, or on what it holds. */
    readonly click: DataOn;

    constructor(item: Bindable, event: EventList) {
        this.click = new DataOn(item, 'click', event);
    }

    /** The moment a word that arrived names. */
    get(name: string): DataOn {
        if (name.toLowerCase() === 'click') return this.click;
        throw new AppException(new Error(`the element has no moment '${name}'`, 'MomentNotFound', 400));
    }
}
