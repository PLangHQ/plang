import AppException from '../../error/exception.js';
import Error from '../../error/this.js';
import type EventList from '../list/this.js';
import Event, { type Bindable, type Run } from '../this.js';

/** A moment of an item (`goal.on.call`): what runs before it and after, for the actor whose events these are. `T`: what the moment
 *  is about, which is what an event is handed. */
export default abstract class On<T> {
    readonly #item: Bindable;
    readonly #name: string;
    readonly #event: EventList;

    constructor(item: Bindable, name: string, event: EventList) {
        this.#item = item;
        this.#name = name;
        this.#event = event;
    }

    before(run: Run<T>): void { this.#event.add(new Event(this.#item, this.#name, 'before', run)); }
    after(run: Run<T>): void { this.#event.add(new Event(this.#item, this.#name, 'after', run)); }

    /** Binds `run` when a word that arrived says: `before` or `after`. */
    bind(when: string, run: Run<T>): void {
        switch (when.toLowerCase()) {
            case 'before': this.before(run); break;
            case 'after': this.after(run); break;
            default: throw new AppException(new Error(`an event runs before or after, and never '${when}'`, 'EventInvalid', 400));
        }
    }

    /** What the moment about `about` comes to when a before stopped it. */
    protected abstract stopped(about: T): T;

    /** What the moment about `about` comes to when it failed with `error`. */
    protected abstract failed(about: T, error: Error): T;

    /** The moment itself, `work`, on `about`. A before that answers false stops it, and so does one that throws; any other answer
     *  lets it go on. `stop` is told, and at once when no before had to be waited for. What is after always runs, on the result as
     *  it stands. An event's own failure is thrown when all have run. */
    async start(about: T, work: () => Promise<T>, stop: () => void = () => undefined): Promise<T> {
        let failure = null as Error | null;
        let result = this.stopped(about);
        const attempt = async (step: () => Promise<void>): Promise<void> => {
            try { await step(); }
            catch (thrown) {
                failure = Error.from(thrown);
                result = this.failed(about, failure);
            }
        };
        await attempt(async () => {
            try {
                for (const event of this.#event.of(this.#item, this.#name, 'before')) {
                    const answer = event.run(about as never);
                    // an answer that is here is not waited for: the browser goes on with a click as soon as it is handled
                    if ((answer instanceof Promise ? await answer : answer) !== false) continue;
                    stop();
                    return;
                }
            }
            catch (thrown) {
                stop();
                throw thrown;
            }
            result = await work();
        });
        for (const event of this.#event.of(this.#item, this.#name, 'after'))
            await attempt(async () => { await event.run(result as never); });
        if (failure !== null) throw new AppException(failure);
        return result;
    }
}
