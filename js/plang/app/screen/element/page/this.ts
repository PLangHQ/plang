import type Message from '../../../channel/type/message/this.js';
import type Data from '../../../data/this.js';
import Element, { type Target } from '../this.js';

/** The page itself. An answer that names no element is the page: its title, its body, and its address in the history. */
export default class Page extends Element implements Target {
    #address = this.#current;

    // when what is shown was asked for
    #asked = 0;

    get #current(): string { return location.pathname + location.search; }

    /** Whether what is shown is what the address says. */
    get isShown(): boolean { return this.#address === this.#current; }

    override get target(): Target { return this; }

    protected override get failure(): globalThis.Element | null { return this.node.firstElementChild; }
    protected override placeFailure(part: DocumentFragment): void { this.place('prepend', part); }

    /** Shows `data` as the page, unless the person has gone on: a page asked for later is shown, or the address was left. */
    async land(message: Message, verb: string, data: Data): Promise<void> {
        const part = await this.draw(data);
        if (message.started < this.#asked || message.isLeft) return;
        if (verb === 'replace') this.#turn(message, part);
        this.place(verb, part);
        if (verb === 'replace' && message.goal.url.hash !== '')
            document.getElementById(decodeURIComponent(message.goal.url.hash.slice(1)))?.scrollIntoView();
    }

    // the address goes first: what the part runs reads its own
    #turn({ started, goal }: Message, part: DocumentFragment): void {
        this.#asked = started;
        if (!goal.isCurrent) {
            history.pushState(null, '', goal.url);
            scrollTo(0, 0);
        }
        this.#address = this.#current;
        const title = part.querySelector('title');
        if (title?.parentNode !== part) return;
        document.title = title.textContent;
        title.remove();
    }
}
