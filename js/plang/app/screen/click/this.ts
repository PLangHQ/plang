import type ShownError from '../error/this.js';

/** A click: what it was on, and the errors that were on the screen when it came. One on a submit button submits its form, and the
 *  two are one ask. */
export default class Click {
    constructor(readonly target: EventTarget | null, readonly error: readonly ShownError[]) { }

    /** Whether it is what `submitter`, the button that submits a form, was clicked by. Enter in an input clicks it too; a script that
     *  submits names none. */
    submits(submitter: HTMLElement | null): boolean {
        return submitter !== null && this.target instanceof Node && submitter.contains(this.target);
    }
}
