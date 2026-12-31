import type Context from '../actor/context/this.js';

/** The screen's writer: a value writes what it looks like, and `fragment` is that, to be put on the page. */
export default class ScreenWriter {
    readonly fragment = document.createDocumentFragment();

    // as parsed: one that was parsed here never runs
    readonly #script: HTMLScriptElement[] = [];

    /** `context`: who asks for the write. */
    constructor(readonly context: Context) { }

    /** Characters, never read as html. */
    text(characters: string): void { this.fragment.append(characters); }

    element(element: globalThis.Element): void { this.fragment.append(element); }

    /** Html. Its scripts wait for `run`. */
    html(source: string): void {
        const template = document.createElement('template');
        template.innerHTML = source;
        this.#script.push(...template.content.querySelectorAll<HTMLScriptElement>('script:not(noscript *)'));
        this.fragment.append(template.content);
    }

    /** Runs the scripts of what was written, once it is on the page, as a direct load of it would: each when the one before it has
     *  run, then the deferred ones. */
    async run(): Promise<void> {
        const deferred = this.#script.filter(script => this.#isDeferred(script));
        for (const script of this.#script) if (!deferred.includes(script)) await this.#run(script);
        for (const script of deferred) await this.#run(script);
    }

    #isDeferred(script: HTMLScriptElement): boolean {
        return !script.hasAttribute('async') && (script.type === 'module' || script.hasAttribute('src') && script.hasAttribute('defer'));
    }

    // a script made anew runs as soon as it is on the page; one loaded from elsewhere says when it has
    async #run(parsed: HTMLScriptElement): Promise<void> {
        if (!parsed.isConnected) return;   // one before it took it off the page
        const script = document.createElement('script');
        for (const { name, value } of parsed.attributes) script.setAttribute(name, value);
        script.async = parsed.hasAttribute('async');
        script.textContent = parsed.textContent;
        const ran = new Promise<void>(done => {
            script.addEventListener('load', () => done());
            script.addEventListener('error', () => done());
        });
        parsed.replaceWith(script);
        if (this.#isWaitedFor(script)) await ran;
    }

    // the browser keeps the deferred ones in order itself, and one it won't run (a json's, a nomodule, one `for` an `event`) never says it has
    #isWaitedFor(script: HTMLScriptElement): boolean {
        return script.hasAttribute('src') && !script.async && !script.noModule && !script.matches('[for][event]') && !this.#isDeferred(script)
            && /^((text|application)\/(x-)?(java|ecma)script)?$/i.test(script.type.trim());
    }
}
