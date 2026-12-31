import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import type EventList from '../../../event/list/this.js';
import DataOn from '../../../event/on/data/this.js';
import type { Bindable } from '../../../event/this.js';

/** The moments of an element. */
export default class ElementOn {
    /** A click on it, or on what it holds. */
    readonly click: DataOn;

    /** A form's: before its data is sent and after the answer is shown. */
    readonly submit: DataOn;

    constructor(item: Bindable, event: EventList) {
        this.click = new DataOn(item, 'click', event);
        this.submit = new DataOn(item, 'submit', event);
    }

    /** The moment a word that arrived names. */
    get(name: string): DataOn {
        switch (name.toLowerCase()) {
            case 'click': return this.click;
            case 'submit': return this.submit;
            default: throw new AppException(new Error(`an element has no moment '${name}': it has click, submit`, 'MomentNotFound', 400));
        }
    }
}
