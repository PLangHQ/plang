import type Message from '../../channel/type/message/this.js';
import type Data from '../../data/this.js';
import AppException from '../../error/exception.js';
import Error from '../../error/this.js';
import type On from '../../event/on/this.js';
import type App from '../../this.js';
import ScreenWriter from '../writer.js';

/** Where an answer lands that names no element: some elements, or the page. */
export interface Target {
    land(message: Message, verb: string, data: Data): Promise<void>;
}

/** An element of the page. It shows a Data, and what it asked for that failed. */
export default class Element {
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

    /** What stands where an error of this element would. */
    protected get neighbor(): globalThis.Element | null { return this.node.nextElementSibling; }

    /** Writes what `data` shows to this element, the way `verb` says. */
    async write(verb: string, data: Data): Promise<void> {
        const writer = await this.draw(data);
        this.place(verb, writer.fragment);
        await writer.run();
    }

    /** Shows `error` with this element, or on the page when this element is no longer on it. Answers what it is shown as. */
    async fail(error: Error): Promise<readonly globalThis.Element[]> {
        if (!this.node.isConnected) return this.app.screen.page.fail(error);
        const context = this.app.actor.user.context;
        console.error(await error.letters(context));
        const writer = await this.draw(context.error(error));
        const elements = [...writer.fragment.children];
        this.stand(elements);
        return elements;
    }

    /** Takes away the errors that stand with this element: it asks again. What is taken away is an error no more. */
    clear(): void {
        for (const element of this.#error) {
            element.classList.remove(Error.shown);
            element.remove();
        }
    }

    /** Puts `elements`, errors, with this element, behind the ones that stand there: they read in the order they came. */
    stand(elements: readonly globalThis.Element[]): void {
        const last = this.#error.at(-1);
        if (last) return last.after(...elements);
        const part = document.createDocumentFragment();
        part.append(...elements);
        this.place(this.beside, part);
    }

    // the errors that stand with it, in their order
    get #error(): readonly globalThis.Element[] {
        const elements: globalThis.Element[] = [];
        for (let element = this.neighbor; element?.classList.contains(Error.shown); element = element.nextElementSibling)
            elements.push(element);
        return elements;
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

    /** `work`, the moment `on` of something this element asked for. An event of it that fails is shown here. */
    async start(on: On, data: Data, work: () => Promise<Data>): Promise<Data> {
        try { return await on.start(data, work); }
        catch (thrown) {
            const error = Error.from(thrown);
            await this.fail(error);
            return data.context.error(error);
        }
    }
}
