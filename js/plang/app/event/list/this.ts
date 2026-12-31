import type Event from '../this.js';

/** An actor's events, in the order bound. */
export default class EventList {
    #event: readonly Event[] = [];

    add(event: Event): void { this.#event = [...this.#event, event]; }

    /** The events that run `when` the moment `name` of `item` comes. */
    of(item: object, name: string, when: 'before' | 'after'): readonly Event[] {
        return this.#event.filter(event => event.name === name && event.when === when && event.item.has(item));
    }
}
