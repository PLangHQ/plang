import type App from '../../../this.js';
import Selector from '../selector/this.js';

/** The page's elements, by CSS selector. */
export default class ElementList {
    readonly #app: App;

    constructor(app: App) { this.#app = app; }

    /** The elements `selector` names. */
    get(selector: string): Selector { return new Selector(selector, this.#app); }
}
