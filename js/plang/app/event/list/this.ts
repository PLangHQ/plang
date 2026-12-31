import type Answer from '../../channel/answer/this.js';
import type Event from '../this.js';

/** An actor's events, in the order bound. */
export default class EventList {
    // of moments about different things: each is run by the moment that bound it
    #event: readonly Event<never>[] = [];

    /** Holds `event`, in the place of the one it repeats when there is one. Those of an element that was taken off the page go. */
    add(event: Event<never>): void {
        const list = this.#event.filter(event => event.item.isConnected !== false);
        this.#event = list.some(other => event.repeats(other)) ? list.map(other => event.repeats(other) ? event : other) : [...list, event];
    }

    /** What `answer` brought is the page now: the events that came with the one before go. */
    keep(answer: Answer): void { this.#event = this.#event.filter(event => event.stays(answer)); }

    /** Whether the person asks something when the moment `name` of `item` comes. */
    isAsk(item: object, name: string): boolean {
        return this.#event.some(event => event.isAsk && event.name === name && event.item.has(item));
    }

    /** The events that run `when` the moment `name` of `item` comes. */
    of(item: object, name: string, when: 'before' | 'after'): readonly Event<never>[] {
        return this.#event.filter(event => event.name === name && event.when === when && event.item.has(item));
    }
}
