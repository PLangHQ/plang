import type Data from '../../../data/this.js';
import Goal from '../../../goal/this.js';
import type App from '../../../this.js';
import type ShownError from '../../error/this.js';
import Element from '../this.js';
import FormOn from './on/this.js';

// off what all forms share: an input may be named as one of these
const { requestSubmit } = HTMLFormElement.prototype;
const { addEventListener, removeEventListener } = EventTarget.prototype;

/** A form: its data is a dict of its inputs, and submitted, it calls the goal its action names. */
export default class Form extends Element {
    declare protected readonly node: HTMLFormElement;
    readonly #submitter: HTMLButtonElement | HTMLInputElement | null;

    /** `submitter`: the button that submits it, whose own name, action and method count, as in the browser. */
    constructor(node: HTMLFormElement, app: App, submitter: HTMLElement | null = null) {
        super(node, app);
        this.#submitter = submitter as HTMLButtonElement | HTMLInputElement | null;
    }

    override get on(): FormOn { return new FormOn(this, this.app.actor.user.event); }

    override get isNavigation(): boolean { return this.target === this.app.screen.page; }

    /** Whether submitting it is plang's. One with a file to send stays the browser's. */
    get takes(): boolean {
        return this.isPlangs(this.#action, this.#says('target')) && this.#method !== 'dialog'
            && !this.#elements.some(input => input.matches('input[type=file]'));
    }

    /** What it holds: each input's value as the type it is of, under its name. One name on several is a list. */
    get data(): Data {
        const entries: [string, unknown][] = [];
        for (const [name, inputs] of this.#inputs) {
            const values = inputs.flatMap(input => this.#value(input));
            const isMany = inputs.length > 1 && inputs.some(input => !(input instanceof HTMLInputElement && input.type === 'radio'))
                || inputs.some(input => input instanceof HTMLSelectElement && input.multiple);
            if (isMany || values.length > 0) entries.push([name, isMany ? values : values[0]]);
        }
        return this.app.actor.user.context.ok(Object.fromEntries(entries));
    }

    /** Sends it: a form that gets asks for its address with the inputs in the query, any other sends its data.
     *  `error`: the errors shown before the person asked, which is at the click when a click submits it. */
    submit(error?: readonly ShownError[]): Promise<Data> {
        this.clear(error);
        // what is sent is read when it is sent: a before may have filled something in
        return this.start(this.on.submit, this.data, () => this.#method === 'get'
            ? new Goal(this.#query, this.app).start(this)
            : new Goal(this.#action, this.app).start(this, this.data));
    }

    /** Its button is pressed: the browser checks its inputs and submits it. One that a before disabled against a second click still
     *  submits the first, and a form the browser sends itself says which it was. */
    press(): void {
        const add = (event: Event): void => {
            const button = this.#button;
            if (button?.matches(':disabled')) (event as FormDataEvent).formData.append(button.name, button.value);
        };
        const isBrowsers = !this.takes;
        if (isBrowsers) addEventListener.call(this.node, 'formdata', add);
        try { requestSubmit.call(this.node, this.#submitter); }
        finally { if (isBrowsers) removeEventListener.call(this.node, 'formdata', add); }
    }

    // off what all forms share, as the rest of a node: an input may be named `elements`
    get #elements(): readonly globalThis.Element[] {
        return Array.from(Reflect.get(HTMLFormElement.prototype, 'elements', this.node) as HTMLFormControlsCollection);
    }

    #says(name: 'action' | 'method' | 'target'): string | null {
        return this.#submitter?.getAttribute(`form${name}`) ?? this.attribute(name);
    }

    get #action(): string { return this.#says('action') || location.href; }
    get #method(): string { return (this.#says('method') || 'get').toLowerCase(); }

    // the button that submits it, when it has a name: sent as that and its value, an image too, and though it was disabled since
    // it was pressed
    get #button(): HTMLButtonElement | HTMLInputElement | null { return this.#submitter?.name ? this.#submitter : null; }

    get #query(): string {
        const url = new URL(this.#action, document.baseURI);
        const query = new URLSearchParams();
        for (const [name, value] of new FormData(this.node)) if (typeof value === 'string') query.append(name, value);
        const button = this.#button;
        if (button) query.append(button.name, button.value);
        url.search = query.toString();
        return url.href;
    }

    // what is sent of it, by name: nothing that is disabled, and the button that submits it last
    get #inputs(): ReadonlyMap<string, globalThis.Element[]> {
        const inputs = new Map<string, globalThis.Element[]>();
        for (const input of this.#elements) {
            const name = input.getAttribute('name');
            if (!name || input.matches(':disabled, fieldset, object, output, button, input:is([type=submit], [type=button], [type=reset])')) continue;
            inputs.set(name, [...inputs.get(name) ?? [], input]);
        }
        const button = this.#button;
        if (button) inputs.set(button.name, [...inputs.get(button.name) ?? [], button]);
        return inputs;
    }

    // an input's values: none when it is one of a choice and not chosen
    #value(input: globalThis.Element): readonly unknown[] {
        if (input instanceof HTMLSelectElement) return Array.from(input.selectedOptions, option => option.value);
        if (!(input instanceof HTMLInputElement)) return [(input as HTMLTextAreaElement | HTMLButtonElement).value];
        switch (input.type) {
            case 'number': case 'range':
                if (input.value === '') return [null];
                return [/^-?\d+$/.test(input.value) ? BigInt(input.value) : input.valueAsNumber];
            // one that says what it stands for is a choice; one that doesn't is a yes or no
            case 'checkbox': return input.hasAttribute('value') ? input.checked ? [input.value] : [] : [input.checked];
            case 'radio': return input.checked ? [input.value] : [];
            default: return [input.value];
        }
    }
}
