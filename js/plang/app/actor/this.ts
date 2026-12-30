import type App from '../this.js';
import Context from './context/this.js';

/** Who acts in the app. Every Data is born in the context of one. */
export default class Actor {
    readonly context: Context;

    constructor(readonly name: string, readonly app: App) {
        this.context = new Context(this);
    }
}
