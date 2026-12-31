import type Context from '../actor/context/this.js';

/** The screen's writer: a value writes what it looks like, and `fragment` is that, to be put on the page. */
export default class ScreenWriter {
    readonly fragment = document.createDocumentFragment();

    /** `context`: who asks for the write. */
    constructor(readonly context: Context) { }

    /** Characters, never read as html. */
    text(characters: string): void { this.fragment.append(characters); }

    element(element: globalThis.Element): void { this.fragment.append(element); }

    /** Html as a direct load of it would be: its scripts run once it is on the page, in their order. */
    html(source: string): void {
        const template = document.createElement('template');
        template.innerHTML = source;
        // a parsed script never runs; one made anew does
        for (const parsed of template.content.querySelectorAll('script')) {
            const script = document.createElement('script');
            for (const { name, value } of parsed.attributes) script.setAttribute(name, value);
            script.async = parsed.hasAttribute('async');
            script.textContent = parsed.textContent;
            parsed.replaceWith(script);
        }
        this.fragment.append(template.content);
    }
}
