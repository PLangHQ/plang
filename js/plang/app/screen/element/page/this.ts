import type Message from '../../../channel/type/message/this.js';
import type Data from '../../../data/this.js';
import Element, { type Target } from '../this.js';

/** The page itself. An answer that names no element is the page: its title, its body, and its address in the history. */
export default class Page extends Element implements Target {
    #address = this.#current;

    // whose answer is shown; null when the browser loaded it
    #shown: Message | null = null;

    get #current(): string { return location.pathname + location.search; }

    /** Whether what is shown is what the address says. */
    get isShown(): boolean { return this.#address === this.#current; }

    override get target(): Target { return this; }

    protected override get beside(): string { return 'prepend'; }
    protected override get neighbor(): globalThis.Element | null { return this.node.firstElementChild; }

    /** Whether the person has gone on since they asked `message`: a page asked for later is shown, or the address was left. */
    isPast(message: Message): boolean {
        return message !== this.#shown && (message.isLeft || message.started < (this.#shown?.started ?? 0));
    }

    /** Shows `data` as the page, unless the person has gone on. What is appended goes behind its own answer's page, and no other. */
    async land(message: Message, verb: string, data: Data): Promise<void> {
        const { first, goal } = message;
        const writer = await this.draw(data);
        const isFirst = verb === 'replace';
        if (isFirst ? this.isPast(first) : first !== this.#shown) return;
        if (isFirst) this.#turn(message, writer.fragment);
        this.place(verb, writer.fragment);
        // the page is at this address: the browser goes to its section
        if (isFirst && goal.url.hash !== '') location.replace(goal.url);
        await writer.run();
    }

    // the address goes first: what the part runs reads its own
    #turn({ first, goal }: Message, part: DocumentFragment): void {
        this.#shown = first;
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
