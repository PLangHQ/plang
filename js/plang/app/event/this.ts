import type Data from '../data/this.js';

/** What an event is bound on. It answers which items the event runs for: one goal itself, a pattern every goal it names. */
export interface Bindable {
    has(item: object): boolean;
}

/** What an event runs, handed what its moment is about. Before a moment, the answer `false` cancels it. */
export type Run = (data: Data) => unknown;

/** What is bound: run before or after a moment of what it is bound on. */
export default class Event {
    constructor(readonly item: Bindable, readonly name: string, readonly when: 'before' | 'after', readonly run: Run) { }
}
