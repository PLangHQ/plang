import type App from '../this.js';
import Element from './element/this.js';
import Form from './element/form/this.js';
import Link from './element/link/this.js';
import ElementList from './element/list/this.js';
import Page from './element/page/this.js';
import Script from './element/script/this.js';
import type Selector from './element/selector/this.js';
import ErrorList from './error/list/this.js';
import indexer from '../indexer.js';

/** The page: its elements, and what the person does on it. */
export default class Screen {
    readonly #app: App;
    #element: (ElementList & { readonly [selector: string]: Selector }) | null = null;
    #page: Page | null = null;
    #script: Script | null = null;
    #error: ErrorList | null = null;

    constructor(app: App) { this.#app = app; }

    /** The page's elements, by CSS selector: `app.screen.element["#cart"]`. */
    get element(): ElementList & { readonly [selector: string]: Selector } {
        return this.#element ??= indexer(new ElementList(this.#app));
    }

    /** The page itself: where an answer lands that says no place. */
    get page(): Page { return this.#page ??= new Page(document.body, this.#app); }

    /** The page's own code, as what asks. */
    get script(): Script { return this.#script ??= new Script(document.body, this.#app); }

    /** The errors that are shown. */
    get error(): ErrorList { return this.#error ??= new ErrorList(this.#app); }

    /** From now on the page's links and forms, and the browser's back and forward, go through plang. */
    start(): void {
        const page = this.page;
        const sheet = new CSSStyleSheet();
        sheet.replaceSync(`[hidden][${Element.hidden}] { display: none !important }`);
        document.adoptedStyleSheets.push(sheet);
        document.addEventListener('click', event => {
            const at = event.defaultPrevented ? null : Link.at(event.target, this.#app);
            const link = at?.takes(event) ? at : null;
            if (link !== null) {
                event.preventDefault();
                link.clear();
            }
            void Element.at(event.target, this.#app)?.click(
                async () => link?.follow() ?? this.#app.actor.user.context.ok(),
                () => event.preventDefault());
        });
        document.addEventListener('submit', event => {
            if (event.defaultPrevented) return;
            const form = new Form(event.target as HTMLFormElement, this.#app, event.submitter);
            if (!form.takes) return;
            event.preventDefault();
            void form.submit();
        });
        // a step to a section of the page that is shown comes here too, and asks for nothing
        window.addEventListener('popstate', () => { if (!page.isShown) void page.follow(); });
    }
}
