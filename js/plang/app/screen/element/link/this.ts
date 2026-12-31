import type Data from '../../../data/this.js';
import Goal from '../../../goal/this.js';
import Element from '../this.js';

/** A link: followed, it calls the goal at its address. */
export default class Link extends Element {
    static readonly selector = 'a[href], area[href]';

    get #address(): string { return this.node.getAttribute('href') ?? ''; }

    /** Whether `click` is plang's to follow: a plain one on a link of the site's own. Any other stays the browser's, and so does a
     *  link to a section of the page it is on. */
    takes(click: MouseEvent): boolean {
        return click.button === 0 && !click.ctrlKey && !click.metaKey && !click.shiftKey && !click.altKey
            && !this.node.hasAttribute('download') && this.isPlangs(this.#address, this.node.getAttribute('target')) && !this.#isSection;
    }

    follow(): Promise<Data> {
        this.clear();
        return new Goal(this.#address, this.app).call(undefined, this);
    }

    // `#` alone too: it is the page's top, or a script's button
    get #isSection(): boolean { return this.#address.includes('#') && new Goal(this.#address, this.app).isCurrent; }
}
