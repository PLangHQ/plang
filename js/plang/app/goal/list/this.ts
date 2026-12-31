import type App from '../../this.js';
import GoalPattern from '../pattern/this.js';
import Goal from '../this.js';

/** The server's goals, each by its address. The browser knows no route: any address is a goal, and what is there is the server's
 *  to say. */
export default class GoalList {
    readonly #app: App;

    constructor(app: App) { this.#app = app; }

    /** What a developer names: the goal at `address`, or with a `*` in its path the goals it names. */
    get(address: string): Goal {
        const path = address.split('?', 1)[0] ?? '';
        return path.includes('*') ? new GoalPattern(address, this.#app) : new Goal(address, this.#app);
    }
}
