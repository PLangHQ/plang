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
    /** `isAsk`: what it runs is asked for by the person, as a link's goal is. What the page's own code runs is not. */
    constructor(readonly item: Bindable, readonly name: string, readonly when: 'before' | 'after', readonly run: Run<T>,
        readonly isAsk = false) { }
}
