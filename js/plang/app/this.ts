import ActorList from './actor/list/this.js';
import Store from './store/this.js';
import TypeList from './type/list/this.js';

/** The app: the root everything is reached from. Each part is made at its first ask. */
export default class App {
    #actor: ActorList | null = null;
    #type: TypeList | null = null;
    #store: Store | null = null;

    get actor(): ActorList { return this.#actor ??= new ActorList(this); }

    /** The app's types, each found by its name. */
    get type(): TypeList { return this.#type ??= new TypeList(); }

    /** What the app keeps in this browser. */
    get store(): Store { return this.#store ??= new Store(); }
}
