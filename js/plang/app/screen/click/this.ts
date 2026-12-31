import type ShownError from '../error/this.js';

// a node's members are read off what all nodes share: an input of a form may be named as one
const { closest } = Element.prototype;
const { requestSubmit } = HTMLFormElement.prototype;

/** A click: what it was on, and the errors that were on the screen when it came. One on a submit button submits its form, and the
 *  two are one ask. */
export default class Click {
    readonly #event: MouseEvent;

    // what it was on, and inside that, when it holds a part of its own, what was hit
    readonly #target: EventTarget | null;
    readonly #hit: EventTarget | null;

    #isHeld = false;

    // the same click, for the browser alone
    #again: Event | null = null;

    constructor(event: MouseEvent, readonly error: readonly ShownError[]) {
        this.#event = event;
        this.#target = event.target;
        this.#hit = event.composedPath()[0] ?? null;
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

    /** What the browser was held from is done, unless what was clicked is gone. */
    release(): void {
        if (!this.#isHeld || !(this.#hit instanceof Element) || !Reflect.get(Node.prototype, 'isConnected', this.#hit)) return;
        this.#isHeld = false;
        const button = closest.call(this.#hit, 'button, input') as HTMLButtonElement | HTMLInputElement | null;
        if (button?.form && ['submit', 'image'].includes(button.type)) requestSubmit.call(button.form, button);
        else {
            this.#again = new PointerEvent(this.#event.type, this.#event);
            EventTarget.prototype.dispatchEvent.call(this.#hit, this.#again);
        }
    }
}
