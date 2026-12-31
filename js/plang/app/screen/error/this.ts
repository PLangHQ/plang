import type Message from '../../channel/type/message/this.js';
import type Element from '../element/this.js';

/** An error on the screen: what it is shown as, what asked, and the answer it is part of (none when it is of no answer). */
export default class ShownError {
    #place: Element | null = null;

    constructor(readonly element: globalThis.Element, readonly asker: Element, readonly message: Message | null) { }

    get isSeen(): boolean { return this.element.isConnected; }

    /** Whether it is seen with `place`. */
    isAt(place: Element): boolean { return this.isSeen && this.#place !== null && this.#place.is(place); }

    /** Puts it with `place`: behind `last`, the last that stands there, when there is one. */
    stand(place: Element, last: ShownError | undefined): void {
        if (last) last.element.after(this.element);
        else place.stand(this.element);
        this.#place = place;
    }
}
