import type Data from '../../../data/this.js';
import On from '../../../event/on/this.js';
import type App from '../../../this.js';
import Element from '../this.js';

/** A form: its data is a dict of its inputs, and submitted, it calls the goal its action names. */
export default class Form extends Element {
    readonly #form: HTMLFormElement;
    readonly #submitter: HTMLElement | null;

    /** `submitter`: the button that submits it, whose own name, action and method count, as in the browser. */
    constructor(node: HTMLFormElement, app: App, submitter: HTMLElement | null = null) {
        super(node, app);
        this.#form = node;
        this.#submitter = submitter;
    }

    /** Its moments: `submit`, before its data is sent and after the answer is shown. */
    get on(): { readonly submit: On } { return { submit: new On(this, 'submit', this.app.actor.user.event) }; }

    /** Whether `item` is this form. */
    has(item: object): boolean { return item instanceof Form && item.node === this.node; }

    /** Whether submitting it is plang's. One with a file to send stays the browser's. */
    get takes(): boolean {
        return this.isPlangs(this.#action, this.#says('target')) && this.#method !== 'dialog'
            && this.#form.querySelector('input[type=file]') === null;
    }

    /** What it holds: each input's value as the type it is of, under its name. One name on several is a list. */
    get data(): Data {
        const value: Record<string, unknown> = {};
        for (const [name, inputs] of this.#inputs) {
            const values = inputs.flatMap(input => this.#value(input));
            const isMany = inputs.length > 1 && inputs.some(input => !(input instanceof HTMLInputElement && input.type === 'radio'))
                || inputs.some(input => input instanceof HTMLSelectElement && input.multiple);
            if (isMany || values.length > 0) value[name] = isMany ? values : values[0];
        }
        return this.app.actor.user.context.ok(value);
    }

    /** Sends it: a form that gets asks for its address with the inputs in the query, any other sends its data. */
    submit(): Promise<Data> {
        // what is sent is read when it is sent: a before may have filled something in
        return this.start(this.on.submit, this.data, () => this.#method === 'get'
            ? this.app.goal.get(this.#query).call(undefined, this)
            : this.app.goal.get(this.#action).call(this.data, this));
    }

    // read as attributes: an input named `action` hides the form's own member of that name
    #says(name: 'action' | 'method' | 'target'): string | null {
        return this.#submitter?.getAttribute(`form${name}`) ?? this.#form.getAttribute(name);
    }

    get #action(): string { return this.#says('action') || location.href; }
    get #method(): string { return (this.#says('method') || 'get').toLowerCase(); }

    get #query(): string {
        const url = new URL(this.#action, document.baseURI);
        const query = new URLSearchParams();
        for (const [name, value] of new FormData(this.#form, this.#submitter)) if (typeof value === 'string') query.append(name, value);
        url.search = query.toString();
        return url.href;
    }

    // what is sent of it, by name: no button but the one that submits it, and nothing that is disabled
    get #inputs(): ReadonlyMap<string, globalThis.Element[]> {
        const inputs = new Map<string, globalThis.Element[]>();
        for (const input of this.#form.elements) {
            const name = input.getAttribute('name');
            if (!name || input.matches(':disabled, fieldset, object, output')) continue;
            if (input.matches('button, input:is([type=submit], [type=button], [type=reset], [type=image])') && input !== this.#submitter) continue;
            inputs.set(name, [...inputs.get(name) ?? [], input]);
        }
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
