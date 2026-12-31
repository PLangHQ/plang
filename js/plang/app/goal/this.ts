import type { Bindable } from '../event/this.js';
import DataOn from '../event/on/data/this.js';
import Data from '../data/this.js';
import AppException from '../error/exception.js';
import Error from '../error/this.js';
import type Element from '../screen/element/this.js';
import type App from '../this.js';
import type Answer from '../channel/answer/this.js';
import Message from '../channel/type/message/this.js';

/** A goal of the server's, by its address (`/product/list?page=2`). Calling it sends to that address and shows what comes back.
 *  The query is no part of which goal it is. */
export default class Goal implements Bindable {
    readonly url: URL;

    constructor(address: string, protected readonly app: App) { this.url = new URL(address, document.baseURI); }

    /** Its path, as the browser writes one: `/product/list`. */
    get path(): string { return this.url.pathname; }

    /** Whether the page's address is this goal's. */
    get isCurrent(): boolean { return this.url.pathname + this.url.search === location.pathname + location.search; }

    /** Whether its address is this site's. A `data:` address has no site, and a `blob:`, which says this site's origin, is a file the
     *  page made. */
    get isThisSites(): boolean { return this.url.protocol === location.protocol && this.url.origin === location.origin; }

    /** Refuses an address that isn't this site's. What one elsewhere says would run as this site's own, beside the user's key. The
     *  browser refuses a redirect there, but takes a `data:` or a `blob:`. */
    check(): void {
        if (!this.isThisSites)
            throw new AppException(new Error(`${this.url.protocol}//${this.url.host} is not this site: only its own goals are called`,
                'NotThisSite', 403));
    }

    /** Its moments: `call`, before what it is called with is sent, and after the last of the answer is shown. */
    get on(): { readonly call: DataOn } { return { call: new DataOn(this, 'call', this.app.actor.user.event) }; }

    /** Whether `item` is this goal. */
    has(item: object): boolean { return item instanceof Goal && item.url.origin === this.url.origin && item.path === this.path; }

    /** The page's own code calls it with `raw`, a Data or a JavaScript value; with nothing, it is asked for (a GET). The answer is
     *  shown, and the last of it answered: a failure is a Data too, never an exception. */
    call(raw?: unknown): Promise<Data> {
        const script = this.app.screen.script;
        script.clear();
        return this.start(script, raw);
    }

    /** `asker` calls it with `raw`, and says where the answer is shown. `outer`: the answer in which it was asked for. */
    start(asker: Element, raw?: unknown, outer: Answer | null = null): Promise<Data> {
        const context = this.app.actor.user.context;
        const data = raw instanceof Data ? raw : context.ok(raw);
        return asker.start(this.on.call, data, () => new Message(this, raw === undefined ? null : data, asker, outer).start(), outer);
    }
}
