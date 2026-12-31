import type Data from '../../data/this.js';
import AppException from '../../error/exception.js';
import Error from '../../error/this.js';
import type EventList from '../list/this.js';
import Event, { type Bindable, type Run } from '../this.js';

/** A moment of an item (`goal.on.call`): what runs before it and after, for the actor whose events these are. */
export default class On {
    readonly #item: Bindable;
    readonly #name: string;
    readonly #event: EventList;

    constructor(item: Bindable, name: string, event: EventList) {
        this.#item = item;
        this.#name = name;
        this.#event = event;
    }

    before(run: Run): void { this.#event.add(new Event(this.#item, this.#name, 'before', run)); }
    after(run: Run): void { this.#event.add(new Event(this.#item, this.#name, 'after', run)); }

    /** The moment itself, `work`, on `data`. A before that answers false cancels it, and nothing is the result; one that throws
     *  stops it. What is after always runs, on the result as it stands. An event's own failure is thrown when all have run. */
    async start(data: Data, work: () => Promise<Data>): Promise<Data> {
        let failure = null as Error | null;
        let result = data.context.ok();
        const attempt = async (step: () => Promise<void>): Promise<void> => {
            try { await step(); }
            catch (thrown) {
                failure = Error.from(thrown);
                result = data.context.error(failure);
            }
        };
        await attempt(async () => { if (!await this.#isCancelled(data)) result = await work(); });
        for (const event of this.#event.of(this.#item, this.#name, 'after'))
            await attempt(async () => { await event.run(result); });
        if (failure !== null) throw new AppException(failure);
        return result;
    }

    async #isCancelled(data: Data): Promise<boolean> {
        for (const event of this.#event.of(this.#item, this.#name, 'before'))
            if (await event.run(data) === false) return true;
        return false;
    }
}
