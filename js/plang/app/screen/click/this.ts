import type ShownError from '../error/this.js';

// a node's members are read off what all nodes share: an input of a form may be named as one
const { matches } = Element.prototype;
const { requestSubmit } = HTMLFormElement.prototype;

/** A click: what it was on, and the errors that were on the screen when it came. One on a submit button submits its form, and the
 *  two are one ask. */
export default class Click {
    readonly #event: MouseEvent;

    // what the browser acts on: the nearest around what was hit that a click does something to, else that itself. What was hit may
    // be taken off the page while a before waits, and this still be there
    readonly #target: EventTarget | null;

    #isHeld = false;

    // the same click, for the browser alone
    #again: Event | null = null;

    constructor(event: MouseEvent, readonly error: readonly ShownError[]) {
        this.#event = event;
        const path = event.composedPath();
        const target = path.find(node => node instanceof Element
            && matches.call(node, 'button, input, select, textarea, a[href], label, summary')) ?? path[0] ?? null;
        // a click in a label's own control is the control's. Done again on the label, it would come back here, without end
        const control = target instanceof HTMLLabelElement ? target.control : null;
        this.#target = control !== null && path.includes(control) ? control : target;
    }

    /** Whether `event` is this click. */
    is(event: Event): boolean { return event === this.#event; }

    /** Whether `event` is this click done again for the browser: no code is to see it. */
    isAgain(event: Event): boolean { return event === this.#again; }

    /** Whether it is what `submitter`, the button that submits a form, was clicked by. Enter in an input clicks it too; a script that
     *  submits names none. */
    submits(submitter: HTMLElement | null): boolean {
        return submitter !== null && this.#target instanceof Node && submitter.contains(this.#target);
    }

    /** Something has to be waited for: the browser does nothing by itself until `release`. One that was stopped, or that something
     *  else has taken, stays so. */
    hold(): void {
        if (this.#event.defaultPrevented) return;
        this.#event.preventDefault();
        this.#isHeld = true;
    }

    /** What the browser was held from is done, unless what it acts on is gone. */
    release(): void {
        const target = this.#target;
        if (!this.#isHeld || !(target instanceof Element) || !Reflect.get(Node.prototype, 'isConnected', target)) return;
        this.#isHeld = false;
        if ((target instanceof HTMLButtonElement || target instanceof HTMLInputElement) && target.form
            && ['submit', 'image'].includes(target.type)) {
            // one that a before disabled against a second click still submits the first, and a form the browser sends says which it was
            const { disabled } = target;
            if (disabled) target.disabled = false;
            try { requestSubmit.call(target.form, target); }
            finally { if (disabled) target.disabled = true; }
        }
        else {
            this.#again = new PointerEvent(this.#event.type, this.#event);
            EventTarget.prototype.dispatchEvent.call(target, this.#again);
        }
    }
}
