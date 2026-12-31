import type Answer from '../../channel/answer/this.js';
import type Data from '../../data/this.js';
import AppException from '../../error/exception.js';
import Error from '../../error/this.js';
import type { Bindable } from '../../event/this.js';
import type DataOn from '../../event/on/data/this.js';
import Goal from '../../goal/this.js';
import type App from '../../this.js';
import ShownError from '../error/this.js';
import ElementOn from './on/this.js';
import ScreenWriter from '../writer.js';

// A form answers `form.after` with its input named `after`, over what every element has. So a node's members are read here, off what
// all elements share, and no one else holds a node.
const { after, append, before, closest, getAttribute, matches, prepend, querySelector, remove, removeAttribute, replaceChildren,
    replaceWith, scrollIntoView, setAttribute } = globalThis.Element.prototype;

// what html and svg elements have, each their own
const shared = (node: globalThis.Element): HTMLElement | SVGElement =>
    node instanceof SVGElement ? SVGElement.prototype : HTMLElement.prototype;

/** Something that can be asked of an element. */
interface Verb {
    /** Does it. `part`: what it is given, empty when that is nothing. */
    readonly run: (node: globalThis.Element, part: DocumentFragment) => void;

    /** Whether, asked of many, it is of the first: one alone has the focus, and one alone is scrolled to. */
    readonly isOfOne?: boolean;
}

/** Where an answer lands that names no element: some elements, or the page. */
export interface Target {
    land(answer: Answer, verb: string, data: Data): Promise<void>;
}

/** An element of the page. It shows a Data, and what it asked for that failed. */
export default class Element implements Bindable, Target {
    /** What can be asked of an element, each by its verb: the ways a part is written to it, and what takes no part. */
    static readonly #verb: ReadonlyMap<string, Verb> = new Map<string, Verb>([
        ['replace', { run: (node, part) => replaceChildren.call(node, part) }],
        ['append', { run: (node, part) => {
            // one whose id is there already takes that one's place
            for (const child of [...part.children]) {
                const id = getAttribute.call(child, 'id');
                const element = id ? querySelector.call(node, `#${CSS.escape(id)}`) : null;
                if (element) replaceWith.call(element, child);
            }
            append.call(node, part);
        } }],
        ['prepend', { run: (node, part) => prepend.call(node, part) }],
        ['before', { run: (node, part) => before.call(node, part) }],
        ['after', { run: (node, part) => after.call(node, part) }],
        ['show', { run: node => {
            for (const name of ['hidden', Element.hidden]) removeAttribute.call(node, name);
            const style = Reflect.get(shared(node), 'style', node) as CSSStyleDeclaration;
            if (style.display === 'none') style.removeProperty('display');
        } }],
        ['hide', { run: node => { for (const name of ['hidden', Element.hidden]) setAttribute.call(node, name, ''); } }],
        ['focus', { isOfOne: true, run: node => shared(node).focus.call(node) }],
        ['scroll', { isOfOne: true, run: node => scrollIntoView.call(node) }],
        ['remove', { run: node => remove.call(node) }],
    ]);

    /** Marks what `hide` hid, beside `hidden`: a page's own style shows an element for all its `hidden`. */
    static readonly hidden = 'plang-hidden';

    /** What `name` asks of an element. */
    static verb(name: string): Verb {
        const verb = Element.#verb.get(name.toLowerCase());
        if (verb) return verb;
        throw new AppException(new Error(`an element has no '${name}': it has ${[...Element.#verb.keys()].join(', ')}`,
            'VerbNotFound', 400));
    }

    /** The element that `target`, what was clicked, is; null when it is none. */
    static at(target: EventTarget | null, app: App): Element | null {
        return target instanceof globalThis.Element ? new Element(target, app) : null;
    }

    constructor(protected readonly node: globalThis.Element, readonly app: App) { }

    /** The node nearest to `node`, itself or one around it, that `selector` names. */
    protected static closest(node: globalThis.Element, selector: string): globalThis.Element | null { return closest.call(node, selector); }

    /** Whether it is on the page. */
    get isConnected(): boolean { return Reflect.get(Node.prototype, 'isConnected', this.node) as boolean; }

    /** Whether it stands in the page: not gone from it, and not the page itself, what holds it or its head. */
    get isInPage(): boolean { return document.body !== this.node && document.body.contains(this.node); }

    /** Its moments. */
    get on(): ElementOn { return new ElementOn(this, this.app.actor.user.event); }

    /** Whether `item` is this element. */
    has(item: object): boolean { return item instanceof Element && this.is(item); }

    /** Whether `element` is of the same node. */
    is(element: Element): boolean { return element.node === this.node; }

    /** Whether `selector` names it. */
    matches(selector: string): boolean { return matches.call(this.node, selector); }

    /** What its attribute `name` says, or null. */
    protected attribute(name: string): string | null { return getAttribute.call(this.node, name); }

    /** Whether asking from it is going on to another page: a link or a form whose answer is the page. */
    get isNavigation(): boolean { return false; }

    /** Where the answers to its calls go: the elements its `plang-target` names, else the page. */
    get target(): Target {
        const selector = this.attribute('plang-target');
        return selector === null ? this.app.screen.page : this.app.screen.element.get(selector);
    }

    /** The verb an error is written to this element by, to stand with it. */
    protected get beside(): string { return 'after'; }

    /** `answer` brought `verb`, asked of this element: a write is of what `data` shows. */
    async land(answer: Answer, verb: string, data: Data): Promise<void> {
        const writer = await this.draw(data);
        this.place(verb, writer.fragment);
        this.app.screen.error.stand(answer.first);
        await writer.run();
    }

    /** Shows `error`, of something this element asked for. `answer`: the one it is part of. */
    async fail(error: Error, answer: Answer | null = null): Promise<void> {
        console.error(await error.letters(this.app.actor.user.context));
        let isShown = false;
        const show = async (error: Error): Promise<Error> => {
            isShown = true;
            await this.#show(error, answer);
            return error;
        };
        try { await this.app.type.error.on.show.start(error, () => show(error)); }
        catch (thrown) {
            // an event of the moment failed: shown with no moment of its own, or that event would fail again
            if (!isShown) await show(error);
            await show(Error.from(thrown));
        }
    }

    async #show(error: Error, answer: Answer | null): Promise<void> {
        const writer = await this.draw(this.app.actor.user.context.error(error));
        for (const element of [...writer.fragment.children]) this.app.screen.error.add(new ShownError(element, this, answer));
    }

    /** The person clicks it: its moment comes, then those of what is around it, the nearest first, and when no before stopped it,
     *  `work`. `stop` is told when one did. The errors of what a click here asked before go first, those of `error`: what this one
     *  shows stays. */
    click(work: () => Promise<Data>, stop: () => void, error?: readonly ShownError[]): Promise<Data> {
        const path = this.#path;
        for (const element of path) if (element.on.click.isAsk) element.clear(error);
        const { context } = this.app.actor.user;
        return path.reduceRight<() => Promise<Data>>(
            (next, element) => () => element.start(element.on.click, context.ok(), next, null, stop), work)();
    }

    // it and what it stands in, outwards
    get #path(): readonly Element[] {
        const path: Element[] = [this];
        const parent = (node: globalThis.Element): globalThis.Element | null =>
            Reflect.get(Node.prototype, 'parentElement', node) as globalThis.Element | null;
        for (let node = parent(this.node); node !== null; node = parent(node)) path.push(new Element(node, this.app));
        return path;
    }

    /** The person asks from this element: the errors of what they asked before go, those of `error`. */
    clear(error: readonly ShownError[] = this.app.screen.error.list): void { this.app.screen.error.clear(this, error); }

    /** Whether an error of `asker` goes when the person asks from this element: its own; and one that stands on the page, since
     *  its asker is none in it. */
    covers(asker: Element): boolean {
        return this.is(asker) || !asker.isInPage;
    }

    /** Puts `element`, what an error is shown as, with this one. */
    stand(element: globalThis.Element): void {
        const part = document.createDocumentFragment();
        part.append(element);
        this.place(this.beside, part);
    }

    protected async draw(data: Data): Promise<ScreenWriter> {
        const writer = new ScreenWriter(data.context);
        await data.show(writer);
        return writer;
    }

    protected place(verb: string, part: DocumentFragment): void { Element.verb(verb).run(this.node, part); }

    /** Whether what this element asks for at `address`, to be shown in the frame `frame`, goes through plang: the site's own,
     *  shown on this page, unless it says `rel="external"`. */
    protected isPlangs(address: string, frame: string | null): boolean {
        return URL.canParse(address, document.baseURI) && new Goal(address, this.app).isThisSites
            && (frame === null || frame === '' || frame === '_self') && !this.matches('[rel~="external" i]');
    }

    /** `work`, the moment `on` of something this element asked for. An event of it that fails is shown: as part of the answer to
     *  `outer`, when that asked for it. */
    async start(on: DataOn, data: Data, work: () => Promise<Data>, outer: Answer | null = null, stop?: () => void): Promise<Data> {
        try { return await on.start(data, work, stop); }
        catch (thrown) {
            const error = Error.from(thrown);
            await this.fail(error, outer?.first);
            return data.context.error(error);
        }
    }
}
