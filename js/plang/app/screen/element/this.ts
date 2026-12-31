import type Message from '../../channel/type/message/this.js';
import type Data from '../../data/this.js';
import AppException from '../../error/exception.js';
import Error from '../../error/this.js';
import type On from '../../event/on/this.js';
import type App from '../../this.js';
import ShownError from '../error/this.js';
import ScreenWriter from '../writer.js';

/** Where an answer lands that names no element: some elements, or the page. */
export interface Target {
    land(message: Message, verb: string, data: Data): Promise<void>;
}

/** An element of the page. It shows a Data, and what it asked for that failed. */
export default class Element implements Target {
    /** The ways a part is written to an element, each by its verb. */
    static readonly #write: ReadonlyMap<string, (node: globalThis.Element, part: DocumentFragment) => void> = new Map([
        ['replace', (node, part) => node.replaceChildren(part)],
        ['append', (node, part) => {
            // one whose id is there already takes that one's place
            for (const child of [...part.children]) {
                const element = child.id === '' ? null : node.querySelector(`#${CSS.escape(child.id)}`);
                element?.replaceWith(child);
            }
            node.append(part);
        }],
        ['prepend', (node, part) => node.prepend(part)],
        ['before', (node, part) => node.before(part)],
        ['after', (node, part) => node.after(part)],
    ]);

    constructor(readonly node: globalThis.Element, readonly app: App) { }

    /** Where the answers to its calls go: the elements its `plang-target` names, else the page. */
    get target(): Target {
        const selector = this.node.getAttribute('plang-target');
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
        return asker.node === this.node || asker.node === this.app.screen.page.node || !asker.node.isConnected;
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
        return URL.canParse(address, document.baseURI) && new URL(address, document.baseURI).origin === location.origin
            && (frame === null || frame === '' || frame === '_self') && !this.node.matches('[rel~="external" i]');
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
