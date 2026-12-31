import type Message from '../../channel/type/message/this.js';
import type Data from '../../data/this.js';
import AppException from '../../error/exception.js';
import Error from '../../error/this.js';
import type On from '../../event/on/this.js';
import Goal from '../../goal/this.js';
import type App from '../../this.js';
import ShownError from '../error/this.js';
import ScreenWriter from '../writer.js';

// A form answers `form.after` with its input named `after`, over what every element has. So a node's members are read here, off what
// all elements share, and no one else holds a node.
const { after, append, before, closest, getAttribute, matches, prepend, querySelector, replaceChildren, replaceWith } = globalThis.Element.prototype;

/** Where an answer lands that names no element: some elements, or the page. */
export interface Target {
    land(message: Message, verb: string, data: Data): Promise<void>;
}

/** An element of the page. It shows a Data, and what it asked for that failed. */
export default class Element implements Target {
    /** The ways a part is written to an element, each by its verb. */
    static readonly #write: ReadonlyMap<string, (node: globalThis.Element, part: DocumentFragment) => void> = new Map([
        ['replace', (node, part) => replaceChildren.call(node, part)],
        ['append', (node, part) => {
            // one whose id is there already takes that one's place
            for (const child of [...part.children]) {
                const id = getAttribute.call(child, 'id');
                const element = id ? querySelector.call(node, `#${CSS.escape(id)}`) : null;
                if (element) replaceWith.call(element, child);
            }
            append.call(node, part);
        }],
        ['prepend', (node, part) => prepend.call(node, part)],
        ['before', (node, part) => before.call(node, part)],
        ['after', (node, part) => after.call(node, part)],
    ]);

    constructor(protected readonly node: globalThis.Element, readonly app: App) { }

    /** The node nearest to `node`, itself or one around it, that `selector` names. */
    protected static closest(node: globalThis.Element, selector: string): globalThis.Element | null { return closest.call(node, selector); }

    /** Whether it is on the page. */
    get isConnected(): boolean { return Reflect.get(Node.prototype, 'isConnected', this.node) as boolean; }

    /** Whether `element` is of the same node. */
    is(element: Element): boolean { return element.node === this.node; }

    /** Whether `selector` names it. */
    matches(selector: string): boolean { return matches.call(this.node, selector); }

    /** What its attribute `name` says, or null. */
    protected attribute(name: string): string | null { return getAttribute.call(this.node, name); }

    /** Where the answers to its calls go: the elements its `plang-target` names, else the page. */
    get target(): Target {
        const selector = this.attribute('plang-target');
        return selector === null ? this.app.screen.page : this.app.screen.element.get(selector);
    }

    /** The verb an error is written to this element by, to stand with it. */
    protected get beside(): string { return 'after'; }

    /** The answer to `message` writes what `data` shows to this element, the way `verb` says. */
    async land(message: Message, verb: string, data: Data): Promise<void> {
        const writer = await this.draw(data);
        this.place(verb, writer.fragment);
        this.app.screen.error.stand(message.first);
        await writer.run();
    }

    /** Shows `error`, of something this element asked for. `message`: the one whose answer it is part of. */
    async fail(error: Error, message: Message | null = null): Promise<void> {
        const context = this.app.actor.user.context;
        console.error(await error.letters(context));
        const writer = await this.draw(context.error(error));
        for (const element of [...writer.fragment.children]) this.app.screen.error.add(new ShownError(element, this, message));
    }

    /** The person asks from this element: the errors of what they asked before go. */
    clear(): void { this.app.screen.error.clear(this); }

    /** Whether an error of `asker` goes when the person asks from this element: its own; and one on the page, whose asker is the page
     *  or its code, or is gone and can't ask again. */
    covers(asker: Element): boolean {
        return this.is(asker) || this.app.screen.page.is(asker) || !asker.isConnected;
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

    protected place(verb: string, part: DocumentFragment): void {
        const write = Element.#write.get(verb);
        if (!write)
            throw new AppException(new Error(`an element has no '${verb}': it has ${[...Element.#write.keys()].join(', ')}`, 'VerbNotFound', 400));
        write(this.node, part);
    }

    /** Whether what this element asks for at `address`, to be shown in the frame `frame`, goes through plang: the site's own,
     *  shown on this page, unless it says `rel="external"`. */
    protected isPlangs(address: string, frame: string | null): boolean {
        return URL.canParse(address, document.baseURI) && new Goal(address, this.app).isThisSites
            && (frame === null || frame === '' || frame === '_self') && !this.matches('[rel~="external" i]');
    }

    /** `work`, the moment `on` of something this element asked for. An event of it that fails is shown: as part of the answer to
     *  `outer`, when that asked for it. */
    async start(on: On, data: Data, work: () => Promise<Data>, outer: Message | null = null): Promise<Data> {
        try { return await on.start(data, work); }
        catch (thrown) {
            const error = Error.from(thrown);
            await this.fail(error, outer?.first);
            return data.context.error(error);
        }
    }
}
