import type Data from '../../data/this.js';
import Error from '../../error/this.js';
import type App from '../../this.js';
import Goal from '../this.js';

/** The goals a pattern names, now and later: `*` is any run within one part of the address, `**` across parts. */
export default class GoalPattern extends Goal {
    readonly #matcher: RegExp;

    constructor(address: string, app: App) {
        super(address, app);
        const parts = this.path.split(/(\*\*|\*)/).map(part =>
            part === '**' ? '.*' : part === '*' ? '[^/]*' : part.replace(/[\\^$.*+?()[\]{}|]/g, '\\$&'));
        this.#matcher = new RegExp(`^${parts.join('')}$`);
    }

    override has(item: object): boolean {
        return item instanceof Goal && item.url.origin === this.url.origin && this.#matcher.test(item.path);
    }

    /** A pattern names goals; it isn't called. */
    override async call(): Promise<Data> {
        const error = new Error(`'${this.path}' is a pattern of goals: it names them, it can't be called`, 'NotAGoal', 400);
        const script = this.app.screen.script;
        script.clear();
        await script.fail(error);
        return this.app.actor.user.context.error(error);
    }
}
