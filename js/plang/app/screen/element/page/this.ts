import type Answer from '../../../channel/answer/this.js';
import type Data from '../../../data/this.js';
import Goal from '../../../goal/this.js';
import Element from '../this.js';

/** The page itself. An answer that names no element is the page: its title, its body, and its address in the history. */
export default class Page extends Element {
    #address = this.#current;

    // whose answer is shown; null when the browser loaded it
    #shown: Answer | null = null;

    // when what the person last went to was asked for, on the page's own clock
    #since = 0;

    // when what is shown took the place of the page before, on the same clock
    #turned = 0;

    get #current(): string { return location.pathname + location.search; }

    /** Whether what is shown is what the address says. */
    get isShown(): boolean { return this.#address === this.#current; }

    override get target(): Element { return this; }

    override get isNavigation(): boolean { return true; }

    protected override get beside(): string { return 'prepend'; }

    /** The person went back or forward: the page at the address is asked for. */
    follow(): Promise<Data> {
        this.clear();
        this.#since = performance.now();
        return new Goal(location.href, this.app).start(this);
    }

    /** Whether the person has gone on from what `first` answers: what it brings is for a page they have left. */
    isPast(first: Answer): boolean { return first.isLeft || first.started < this.#since; }

    /** Whether what is shown is what `first` is about: the page it was asked on, or the one it brought. One that is to
     *  bring a page the person has gone on from is about neither. */
    shows(first: Answer): boolean {
        return first === this.#shown
            || !first.isDropped && first.started >= this.#turned && !(first.isNavigation && this.isPast(first));
    }

    /** Moves to the address of `goal`, as `first` says, and asks for nothing: what is shown is at that address now. */
    move(first: Answer, goal: Goal, isReplaced: boolean): void {
        this.#since = first.started;
        if (isReplaced) history.replaceState(null, '', goal.url);
        else history.pushState(null, '', goal.url);
        this.#address = this.#current;
    }

    /** Shows `data` as the page, unless the person has gone on. What is appended goes behind its own answer's page, and no other. */
    override async land(answer: Answer, verb: string, data: Data): Promise<void> {
        const { first, place } = answer;
        const writer = await this.draw(data);
        const isFirst = verb === 'replace';
        if (isFirst ? this.isPast(first) : first !== this.#shown) {
            first.drop();
            return;
        }
        if (isFirst) this.#turn(answer, writer.fragment);
        this.place(verb, writer.fragment);
        this.app.screen.error.stand(first);
        // the page is at this address: the browser goes to its section
        if (isFirst && place.url.hash !== '') location.replace(place.url);
        await writer.run();
    }

    // the address goes first: what the part runs reads its own
    #turn({ first, place }: Answer, part: DocumentFragment): void {
        this.#shown = first;
        this.#since = first.started;
        this.#turned = performance.now();
        this.app.screen.error.keep(first);
        this.app.actor.user.event.keep(first);
        if (!place.isCurrent) {
            history.pushState(null, '', place.url);
            scrollTo(0, 0);
        }
        this.#address = this.#current;
        const title = part.querySelector('title');
        if (title?.parentNode !== part) return;
        document.title = title.textContent;
        title.remove();
    }
}
