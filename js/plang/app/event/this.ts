import type Answer from '../channel/answer/this.js';

/** What an event is bound on. It answers which items the event runs for: one goal itself, a pattern every goal it names. */
export interface Bindable {
    has(item: object): boolean;

    /** Of one that is on the page, whether it still is: what is bound on it goes with it. */
    readonly isConnected?: boolean;
}

/** What an event runs, handed what its moment is about. Before a moment, the answer `false` stops it. */
export type Run<T> = (about: T) => unknown;

/** What is bound: run before or after a moment of what it is bound on. */
export default class Event<T> {
    constructor(readonly item: Bindable, readonly name: string, readonly when: 'before' | 'after', readonly run: Run<T>) { }

    /** Whether the person asks for what it runs. What the page's own code runs is not asked for. */
    get isAsk(): boolean { return false; }

    /** Whether it is `event` over again. What the page's own code binds is each its own. */
    repeats(event: Event<never>): boolean { return event === this; }

    /** Whether it stays when the page `answer` brought takes the place of the one before. */
    stays(_answer: Answer): boolean { return true; }
}
