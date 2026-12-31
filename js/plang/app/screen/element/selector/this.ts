import type Answer from '../../../channel/answer/this.js';
import type Data from '../../../data/this.js';
import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import type { Bindable } from '../../../event/this.js';
import type App from '../../../this.js';
import FormOn from '../form/on/this.js';
import Form from '../form/this.js';
import Element, { type Target } from '../this.js';

/** What a CSS selector names: one element of the page or many, now and later. */
export default class Selector implements Bindable, Target {
    readonly #selector: string;
    readonly #app: App;

    /** One that is no CSS selector is refused here, before anything is bound on it. */
    constructor(selector: string, app: App) {
        this.#selector = selector;
        this.#app = app;
        try { document.createDocumentFragment().querySelector(selector); }
        catch { throw this.#refusal('is no CSS selector', 'SelectorInvalid', 400); }
    }

    /** The moments of the elements it names, one that comes to the page later too: `submit` comes of the forms. */
    get on(): FormOn { return new FormOn(this, this.#app.actor.user.event); }

    /** Whether it names the element `item`. */
    has(item: object): boolean { return item instanceof Element && item.matches(this.#selector); }

    /** The elements it names now. One that names none is refused. */
    get named(): readonly Element[] {
        const nodes = [...document.querySelectorAll(this.#selector)];
        if (nodes.length === 0) throw this.#refusal('names no element on the page', 'ElementNotFound', 404);
        return nodes.map(node => node instanceof HTMLFormElement ? new Form(node, this.#app) : new Element(node, this.#app));
    }

    /** `verb` is asked of each element it names, or of the first when it is of one. When the page `answer` is about is
     *  gone, the ones it names here are not the ones it means. */
    async land(answer: Answer, verb: string, data: Data): Promise<void> {
        const { isOfOne } = Element.verb(verb);
        if (answer.isGone) return;
        for (const element of isOfOne ? this.named.slice(0, 1) : this.named) await element.land(answer, verb, data);
    }

    #refusal(reason: string, key: string, status: number): AppException {
        return new AppException(new Error(`'${this.#selector}' ${reason}`, key, status));
    }
}
