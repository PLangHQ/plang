import type App from '../../this.js';
import EventList from '../../event/list/this.js';
import Identity from '../../module/identity/type/identity.js';
import Actor from '../this.js';

/** The person at the browser: the actor that holds a key and signs. */
export default class User extends Actor {
    #identity: Identity | null = null;

    /** What is bound on the page, by its own code and by the server. */
    readonly event = new EventList();

    constructor(app: App) { super('user', app); }

    /** Who the user is. Its key is made, or taken from the store, when something first needs it. */
    get identity(): Identity { return this.#identity ??= Identity.of(this.app.store); }
}
