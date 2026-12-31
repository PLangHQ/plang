import type Message from '../../../channel/type/message/this.js';
import type Data from '../../../data/this.js';
import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import type { Bindable } from '../../../event/this.js';
import On from '../../../event/on/this.js';
import type App from '../../../this.js';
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

    /** The moments of the elements it names, one that comes to the page later too: `submit`, a form's. */
    get on(): { readonly submit: On } { return { submit: new On(this, 'submit', this.#app.actor.user.event) }; }

    /** Whether it names the element `item`. */
    has(item: object): boolean { return item instanceof Element && item.node.matches(this.#selector); }

    /** Writes what `data` shows to each element it names, the way `verb` says. One that names none is refused. */
    async write(verb: string, data: Data): Promise<void> {
        const nodes = [...document.querySelectorAll(this.#selector)];
        if (nodes.length === 0) throw this.#refusal('names no element on the page', 'ElementNotFound', 404);
        for (const node of nodes) await new Element(node, this.#app).write(verb, data);
    }

    land(_message: Message, verb: string, data: Data): Promise<void> { return this.write(verb, data); }

    #refusal(reason: string, key: string, status: number): AppException {
        return new AppException(new Error(`'${this.#selector}' ${reason}`, key, status));
    }
}
