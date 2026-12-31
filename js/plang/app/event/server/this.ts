import type Answer from '../../channel/answer/this.js';
import Event, { type Bindable, type Run } from '../this.js';

/** An event the server bound, in `answer`: it goes with the page that brought it. */
export default class ServerEvent<T> extends Event<T> {
    readonly #answer: Answer;

    // what it runs, as plang writes it
    readonly #action: string;

    constructor(item: Bindable, name: string, when: 'before' | 'after', run: Run<T>, answer: Answer, action: string) {
        super(item, name, when, run);
        this.#answer = answer;
        this.#action = action;
    }

    /** What it runs is asked for by the person, as a link's goal is. */
    override get isAsk(): boolean { return true; }

    /** The same actions, at the same moment of the same item. */
    override repeats(event: Event<never>): boolean {
        return event instanceof ServerEvent && event.#action === this.#action && event.name === this.name && event.when === this.when
            && event.item.has(this.item);
    }

    /** Only when it came with that page. */
    override stays(answer: Answer): boolean { return this.#answer === answer; }
}
