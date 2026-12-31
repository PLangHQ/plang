import Element from '../this.js';

/** The page's own code, when it calls a goal. What it asks lands, and fails, where the page's does. */
export default class Script extends Element {
    override get target(): Element { return this.app.screen.page; }

    protected override get beside(): string { return 'prepend'; }

    /** What it asks takes away the errors of what it asked before, and none of the person's. */
    override covers(asker: Element): boolean { return asker instanceof Script; }
}
