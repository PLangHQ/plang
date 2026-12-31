import type App from '../this.js';
import Click from './click/this.js';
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

    // the last one, until a form is submitted: a click submits once
    #click: Click | null = null;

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
        // on its way in: before any code of the page runs on it
        window.addEventListener('click', event => {
            if (this.#click?.isAgain(event)) event.stopImmediatePropagation();
            else this.#click = new Click(event, this.error.list);
        }, true);
        document.addEventListener('click', event => {
            // code of the page may have clicked something else meanwhile
            const click = this.#click = this.#click?.is(event) ? this.#click : new Click(event, this.error.list);
            const at = event.defaultPrevented ? null : Link.at(event.target, this.#app);
            const link = at?.takes(event) ? at : null;
            if (link !== null) {
                event.preventDefault();
                link.clear(click.error);
            }
            let isPassed = false;
            void Element.at(event.target, this.#app)?.click(
                async () => {
                    isPassed = true;
                    if (link !== null) return link.follow();
                    this.#click = click;
                    click.release(this.#app);
                    return this.#app.actor.user.context.ok();
                },
                () => event.preventDefault(), click.error);
            if (!isPassed) click.hold();
        });
        document.addEventListener('submit', event => {
            const click = this.#click?.submits(event.submitter) ? this.#click : null;
            this.#click = null;
            if (event.defaultPrevented) return;
            const form = new Form(event.target as HTMLFormElement, this.#app, event.submitter);
            if (!form.takes) return;
            event.preventDefault();
            void form.submit(click?.error);
        });
        // a step to a section of the page that is shown comes here too, and asks for nothing
        window.addEventListener('popstate', () => { if (!page.isShown) void page.follow(); });
    }
}
