import type EventList from '../../../../event/list/this.js';
import DataOn from '../../../../event/on/data/this.js';
import type { Bindable } from '../../../../event/this.js';
import ElementOn from '../../on/this.js';

/** The moments of a form: an element's, and its submit. */
export default class FormOn extends ElementOn {
    /** Before its data is sent and after the answer is shown. */
    readonly submit: DataOn;

    constructor(item: Bindable, event: EventList) {
        super(item, event);
        this.submit = new DataOn(item, 'submit', event);
    }

    override get(name: string): DataOn { return name.toLowerCase() === 'submit' ? this.submit : super.get(name); }
}
