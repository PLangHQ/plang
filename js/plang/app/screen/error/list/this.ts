import type Answer from '../../../channel/answer/this.js';
import type App from '../../../this.js';
import type Element from '../../element/this.js';
import type ShownError from '../this.js';

/** The errors on the screen, in the order they came. One stands with what asked, or when that is not in the page, on it. Where it stands
 *  is no part of which it is: what is written between moves nothing here. */
export default class ErrorList {
    readonly #app: App;
    #error: readonly ShownError[] = [];

    constructor(app: App) { this.#app = app; }

    /** Each of them. */
    get list(): readonly ShownError[] { return this.#error; }

    add(error: ShownError): void {
        if (error.answer !== null) this.stand(error.answer);   // the ones before it read before it
        this.#stand(error);
        this.#error = [...this.#error, error];
    }

    /** `asker` asks again: of `before`, the errors shown before it asked, those it covers go, whether they are seen just now or not. */
    clear(asker: Element, before: readonly ShownError[]): void {
        const kept: ShownError[] = [];
        for (const error of this.#error)
            if (before.includes(error) && asker.covers(error.asker)) error.element.remove();
            else kept.push(error);
        this.#error = kept;
    }

    /** The errors of `answer` that something took off the page stand again. */
    stand(answer: Answer): void {
        for (const error of this.#error) if (error.answer === answer && !error.isSeen) this.#stand(error);
    }

    /** `answer` is the page now: the errors of any other went with the one before. */
    keep(answer: Answer): void { this.#error = this.#error.filter(error => error.answer === answer); }

    #stand(error: ShownError): void {
        const place = error.asker.isInPage ? error.asker : this.#app.screen.page;
        error.stand(place, this.#error.filter(other => other.isAt(place)).at(-1));
    }
}
