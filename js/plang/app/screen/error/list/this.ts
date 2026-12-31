import type Message from '../../../channel/type/message/this.js';
import type App from '../../../this.js';
import type Element from '../../element/this.js';
import type ShownError from '../this.js';

/** The errors on the screen, in the order they came. One stands with what asked, or when that is gone, on the page. Where it stands
 *  is no part of which it is: what is written between moves nothing here. */
export default class ErrorList {
    readonly #app: App;
    #error: readonly ShownError[] = [];

    constructor(app: App) { this.#app = app; }

    add(error: ShownError): void {
        if (error.message !== null) this.stand(error.message);   // the ones before it read before it
        this.#stand(error);
        this.#error = [...this.#error, error];
    }

    /** `asker` asks again: the errors it covers go, whether they are seen just now or not. */
    clear(asker: Element): void {
        const kept: ShownError[] = [];
        for (const error of this.#error)
            if (asker.covers(error.asker)) error.element.remove();
            else kept.push(error);
        this.#error = kept;
    }

    /** The errors of the answer to `message` that something took off the page stand again. */
    stand(message: Message): void {
        for (const error of this.#error) if (error.message === message && !error.isSeen) this.#stand(error);
    }

    /** The answer to `message` is the page now: the errors of any other went with the one before. */
    keep(message: Message): void { this.#error = this.#error.filter(error => error.message === message); }

    #stand(error: ShownError): void {
        const place = error.asker.node.isConnected ? error.asker : this.#app.screen.page;
        error.stand(place, this.#error.filter(other => other.isAt(place)).at(-1));
    }
}
