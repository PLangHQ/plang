import type Event from '../this.js';

/** An actor's events, in the order bound. */
export default class EventList {
    // of moments about different things: each is run by the moment that bound it
    #event: readonly Event<never>[] = [];

    /** Holds `event`. Those of an element that was taken off the page go. */
    add(event: Event<never>): void { this.#event = [...this.#event.filter(event => event.item.isConnected !== false), event]; }

    /** The events that run `when` the moment `name` of `item` comes. */
    of(item: object, name: string, when: 'before' | 'after'): readonly Event<never>[] {
        return this.#event.filter(event => event.name === name && event.when === when && event.item.has(item));
    }
}
