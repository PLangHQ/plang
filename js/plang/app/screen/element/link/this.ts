import type Data from '../../../data/this.js';
import Goal from '../../../goal/this.js';
import type App from '../../../this.js';
import Element from '../this.js';

/** A link: followed, it calls the goal at its address. */
export default class Link extends Element {
    /** The link that `target`, what was clicked, is or stands in; null when there is none. */
    static override at(target: EventTarget | null, app: App): Link | null {
        const node = target instanceof globalThis.Element ? Element.closest(target, 'a[href], area[href]') : null;
        return node && new Link(node, app);
    }

    get #address(): string { return this.attribute('href') ?? ''; }

    override get isNavigation(): boolean { return this.target === this.app.screen.page; }

    /** Whether `click` is plang's to follow: a plain one on a link of the site's own. Any other stays the browser's, and so does a
     *  link to a section of the page it is on. */
    takes(click: MouseEvent): boolean {
        return click.button === 0 && !click.ctrlKey && !click.metaKey && !click.shiftKey && !click.altKey
            && this.attribute('download') === null && this.isPlangs(this.#address, this.attribute('target')) && !this.#isSection;
    }

    /** Asks for its address. What the person asked from it before is cleared at the click, before anything of this one runs. */
    follow(): Promise<Data> { return new Goal(this.#address, this.app).start(this); }

    // `#` alone too: it is the page's top, or a script's button
    get #isSection(): boolean { return this.#address.includes('#') && new Goal(this.#address, this.app).isCurrent; }
}
