import type App from '../../this.js';
import Actor from '../this.js';
import User from '../user/this.js';

/** The app's actors: the user at the browser, and the service (the server). */
export default class ActorList {
    #user: User | null = null;
    #service: Actor | null = null;

    constructor(readonly app: App) { }

    get user(): User { return this.#user ??= new User(this.app); }
    get service(): Actor { return this.#service ??= new Actor('service', this.app); }
}
