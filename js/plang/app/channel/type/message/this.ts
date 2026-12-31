import type Data from '../../../data/this.js';
import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import type Goal from '../../../goal/this.js';
import type Element from '../../../screen/element/this.js';
import Answer from '../../answer/this.js';

/** One request, and the answer that comes back to it. What is sent is signed for this request alone; the answer is one Data a line. */
export default class Message extends Answer {
    /** The most bytes one line of an answer has. */
    static readonly #cap = 16 * 1024 * 1024;
    static readonly #format = 'application/plang';
    static readonly #newline = 10;

    readonly #data: Data | null;

    /** `data`: what is sent in the body; null when there is none. `outer`: the answer in which this was asked for. */
    constructor(goal: Goal, data: Data | null, asker: Element, outer: Answer | null = null) {
        super(goal, asker, outer);
        this.#data = data;
    }

    override get isNavigation(): boolean { return this.asker.isNavigation; }

    /** Sends it and lands what comes back; answers what the last of that came to. */
    async start(): Promise<Data> {
        let answer: Data | null = null;
        try {
            const response = await this.#send();
            if (response.body !== null)
                for await (const line of this.#lines(response.body))
                    if (line.trim() !== '') answer = await this.arrived(this.app.type.plang.decode(line, this.context));
            if (answer === null && !response.ok)
                throw new AppException(new Error(`${this.goal.path} answered ${response.status} and nothing more`, 'NoAnswer', response.status));
        }
        catch (thrown) { answer = await this.arrived(this.context.error(Error.from(thrown))); }
        return answer ?? this.context.ok();
    }

    async #send(): Promise<Response> {
        const user = this.app.actor.user;
        const method = this.#data === null ? 'GET' : 'POST';
        this.goal.check();   // before anything is signed
        const url = new URL(this.goal.url);
        url.hash = '';   // a section is the browser's own, and never sent
        const text = await this.#signed(this.#data ?? user.context.ok(), `plang request ${method} ${url.href}`);
        // never the browser's own cache: back to this address from another site would show the Data in place of the page
        const request: RequestInit = { method, cache: 'no-store', mode: 'same-origin' };
        const response = await this.#connected(() => fetch(url, this.#data === null
            ? { ...request, headers: { Accept: Message.#format, 'X-Signature': text } }
            : { ...request, headers: { Accept: Message.#format, 'Content-Type': Message.#format }, body: text }));
        if (!response.headers.get('Content-Type')?.startsWith(Message.#format))
            throw new AppException(new Error(`${url.pathname} answered ${response.status} and nothing in plang's format`, 'NotPlang', 502,
                { fixSuggestion: 'a link to what is no page of plang, a file say, takes rel="external"' }));
        return response;
    }

    // a copy is signed: whoever gave the Data keeps it as it was
    async #signed(data: Data, contract: string): Promise<string> {
        const user = this.app.actor.user;
        const signed = await user.identity.sign(data.copy(), [contract]);
        const text = signed.success ? await this.app.type.plang.encode(signed, user.context) : signed;
        if (text.error) throw new AppException(text.error);
        return (await text.value()).letters(user.context);
    }

    async #connected<T>(ask: () => Promise<T>): Promise<T> {
        try { return await ask(); }
        catch (thrown) {
            throw new AppException(new Error(`the connection to ${this.goal.url.host} failed: ${String(thrown)}`, 'ConnectionFailed', 503));
        }
    }

    // the answer's lines, each as soon as it is whole
    async *#lines(body: ReadableStream<Uint8Array<ArrayBuffer>>): AsyncGenerator<string> {
        const reader = body.getReader();
        let part: Uint8Array<ArrayBuffer>[] = [], size = 0;
        const add = (bytes: Uint8Array<ArrayBuffer>): void => {
            part.push(bytes);
            size += bytes.length;
            if (size > Message.#cap)
                throw new AppException(new Error(`a line of the answer is larger than ${Message.#cap} bytes`, 'AnswerTooLarge', 413));
        };
        const line = (): Promise<string> => {
            const whole = new Blob(part);
            part = [];
            size = 0;
            return whole.text();
        };
        try {
            for (;;) {
                const { value } = await this.#connected(() => reader.read());
                if (value === undefined) break;
                let start = 0;
                for (let end = value.indexOf(Message.#newline); end >= 0; end = value.indexOf(Message.#newline, start)) {
                    add(value.subarray(start, end));
                    yield await line();
                    start = end + 1;
                }
                add(value.subarray(start));
            }
            yield await line();
        }
        finally { await reader.cancel().catch(() => undefined); }   // one that was stopped sends no more
    }
}
