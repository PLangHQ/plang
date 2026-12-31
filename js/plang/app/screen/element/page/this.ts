import type Message from '../../../channel/type/message/this.js';
import type Data from '../../../data/this.js';
import Goal from '../../../goal/this.js';
import Element from '../this.js';

/** The page itself. An answer that names no element is the page: its title, its body, and its address in the history. */
export default class Page extends Element {
    #address = this.#current;

    // whose answer is shown; null when the browser loaded it
    #shown: Message | null = null;

    get #current(): string { return location.pathname + location.search; }

    /** Whether what is shown is what the address says. */
    get isShown(): boolean { return this.#address === this.#current; }

    override get target(): Element { return this; }

    protected override get beside(): string { return 'prepend'; }

    /** The person went back or forward: the page at the address is asked for. */
    follow(): Promise<Data> {
        this.clear();
        return new Goal(location.href, this.app).start(this);
    }

    /** Shows `data` as the page, unless the person has gone on. What is appended goes behind its own answer's page, and no other. */
    override async land(message: Message, verb: string, data: Data): Promise<void> {
        const { first, goal } = message;
        const writer = await this.draw(data);
        const isFirst = verb === 'replace';
        if (isFirst ? first.isLeft || first.started < (this.#shown?.started ?? 0) : first !== this.#shown) return;
        if (isFirst) this.#turn(message, writer.fragment);
        this.place(verb, writer.fragment);
        this.app.screen.error.stand(first);
        // the page is at this address: the browser goes to its section
        if (isFirst && goal.url.hash !== '') location.replace(goal.url);
        await writer.run();
    }

    // the address goes first: what the part runs reads its own
    #turn({ first, goal }: Message, part: DocumentFragment): void {
        this.#shown = first;
        this.app.screen.error.keep(first);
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
