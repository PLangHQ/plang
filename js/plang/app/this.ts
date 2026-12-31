import ActorList from './actor/list/this.js';
import GoalList from './goal/list/this.js';
import type Goal from './goal/this.js';
import indexer from './indexer.js';
import Screen from './screen/this.js';
import Store from './store/this.js';
import TypeList from './type/list/this.js';

/** The app: the root everything is reached from. Each part is made at its first ask. */
export default class App {
    #actor: ActorList | null = null;
    #type: TypeList | null = null;
    #store: Store | null = null;
    #screen: Screen | null = null;
    #goal: (GoalList & { readonly [address: string]: Goal }) | null = null;

    get actor(): ActorList { return this.#actor ??= new ActorList(this); }

    /** The app's types, each found by its name. */
    get type(): TypeList { return this.#type ??= new TypeList(this); }

    /** The server's goals, each by its address: `app.goal["/product/list"]`. */
    get goal(): GoalList & { readonly [address: string]: Goal } { return this.#goal ??= indexer(new GoalList(this)); }

    /** The page. */
    get screen(): Screen { return this.#screen ??= new Screen(this); }

    /** What the app keeps in this browser. */
    get store(): Store { return this.#store ??= new Store(); }
}
